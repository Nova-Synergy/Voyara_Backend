
import os
import re
import time
import requests

# Configuration
SONAR_URL = "https://sonarcloud.io"
SONAR_TOKEN = os.environ["SONAR_TOKEN"]
SONAR_PROJECT_KEY = os.environ["SONAR_PROJECT_KEY"]

GITHUB_TOKEN = os.environ["GITHUB_TOKEN"]
REPOSITORY = os.environ["GITHUB_REPOSITORY"]

GITHUB_API = f"https://api.github.com/repos/{REPOSITORY}"

SONAR_HEADERS = {
    "Authorization": f"Bearer {SONAR_TOKEN}"
}

GITHUB_HEADERS = {
    "Authorization": f"Bearer {GITHUB_TOKEN}",
    "Accept": "application/vnd.github+json",
    "X-GitHub-Api-Version": "2022-11-28"
}

session = requests.Session()


def sonar_get(endpoint, params):
    response = session.get(
        f"{SONAR_URL}{endpoint}",
        headers=SONAR_HEADERS,
        params=params,
        timeout=30
    )
    response.raise_for_status()
    return response.json()


def github_request(method, endpoint, **kwargs):
    response = session.request(
        method,
        f"{GITHUB_API}{endpoint}",
        headers=GITHUB_HEADERS,
        timeout=30,
        **kwargs
    )
    response.raise_for_status()
    return response.json()


def wait_for_analysis():
    report_path = ".sonarqube/out/.sonar/report-task.txt"

    if not os.path.exists(report_path):
        raise FileNotFoundError(
            f"SonarQube report not found: {report_path}"
        )

    with open(report_path, encoding="utf-8") as file:
        properties = dict(
            line.strip().split("=", 1)
            for line in file
            if "=" in line
        )

    task_id = properties["ceTaskId"]

    for attempt in range(60):
        data = sonar_get(
            "/api/ce/task",
            {"id": task_id}
        )

        status = data["task"]["status"]

        if status == "SUCCESS":
            print("Analysis completed successfully.")
            return

        if status in ("FAILED", "CANCELED"):
            raise RuntimeError(
                f"SonarQube analysis status: {status}"
            )

        print(f"Waiting for analysis: {status}")
        time.sleep(10)

    raise TimeoutError("SonarQube analysis timed out.")


def get_paginated_sonar_results(endpoint, params, field):
    results = []
    page = 1

    while True:
        query = {
            **params,
            "p": page,
            "ps": 500
        }

        data = sonar_get(endpoint, query)
        batch = data.get(field, [])

        results.extend(batch)

        if len(batch) < 500:
            break

        page += 1

    return results


def get_sonar_issues():
    return get_paginated_sonar_results(
        "/api/issues/search",
        {
            "componentKeys": SONAR_PROJECT_KEY,
            "resolved": "false"
        },
        "issues"
    )


def get_sonar_hotspots():
    return get_paginated_sonar_results(
        "/api/hotspots/search",
        {
            "projectKey": SONAR_PROJECT_KEY,
            "status": "TO_REVIEW"
        },
        "hotspots"
    )


def get_github_issues():
    results = []
    page = 1

    while True:
        batch = github_request(
            "GET",
            "/issues",
            params={
                "state": "all",
                "per_page": 100,
                "page": page
            }
        )

        batch = [
            item for item in batch
            if "pull_request" not in item
        ]

        results.extend(batch)

        if len(batch) < 100:
            break

        page += 1

    return results


def get_sonar_marker(body):
    match = re.search(
        r"<!-- sonar-finding-key: (.+?) -->",
        body or ""
    )
    return match.group(1).strip() if match else None


def build_finding(finding, is_hotspot=False):
    original_key = finding["key"]
    key = (
        f"hotspot:{original_key}"
        if is_hotspot
        else f"issue:{original_key}"
    )

    message = finding.get(
        "message",
        "Security hotspot requires review"
        if is_hotspot else "No description provided"
    )

    severity = (
        finding.get("vulnerabilityProbability", "UNKNOWN")
        if is_hotspot
        else finding.get("severity", "UNKNOWN")
    )

    finding_type = (
        "SECURITY_HOTSPOT"
        if is_hotspot
        else finding.get("type", "UNKNOWN")
    )

    component = finding.get("component", "Unknown")
    line = finding.get("line", "N/A")
    rule = finding.get("rule", "N/A")

    title = f"[SonarQube] [{finding_type}] {message}"
    title = title[:250]

    body = f"""\
<!-- sonar-finding-key: {key} -->

## SonarQube Finding

| Property | Value |
|---|---|
| Type | {finding_type} |
| Severity / Probability | {severity} |
| Rule | {rule} |
| Component | {component} |
| Line | {line} |

### Description

{message}

### Original SonarQube Finding

[Open in SonarQube Cloud](https://sonarcloud.io/project/issues?id={SONAR_PROJECT_KEY}&issues={original_key})

---
*Automatically synchronized from SonarQube Cloud.*
"""

    return key, title, body


def synchronize_finding(finding, existing, is_hotspot=False):
    key, title, body = build_finding(finding, is_hotspot)

    old_issue = existing.get(key)

    if old_issue:
        if (
            old_issue.get("title") == title
            and old_issue.get("body") == body
            and old_issue.get("state") == "open"
        ):
            print(f"Unchanged: #{old_issue['number']}")
            return

        updated = github_request(
            "PATCH",
            f"/issues/{old_issue['number']}",
            json={
                "title": title,
                "body": body,
                "state": "open"
            }
        )

        print(f"Updated issue #{updated['number']}")

    else:
        created = github_request(
            "POST",
            "/issues",
            json={
                "title": title,
                "body": body
            }
        )

        existing[key] = created
        print(f"Created issue #{created['number']}")


def main():
    wait_for_analysis()

    sonar_issues = get_sonar_issues()
    hotspots = get_sonar_hotspots()

    github_issues = get_github_issues()

    existing = {}

    for issue in github_issues:
        key = get_sonar_marker(issue.get("body"))
        if key:
            existing[key] = issue

    print(f"Regular findings: {len(sonar_issues)}")
    print(f"Security hotspots: {len(hotspots)}")

    for finding in sonar_issues:
        synchronize_finding(finding, existing)

    for hotspot in hotspots:
        synchronize_finding(
            hotspot,
            existing,
            is_hotspot=True
        )

    print("Synchronization completed successfully.")


if __name__ == "__main__":
    main()
