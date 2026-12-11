
import os
import re
import time
from pathlib import Path
from urllib.parse import quote

import requests
from requests.adapters import HTTPAdapter
from urllib3.util.retry import Retry


# ============================================================
# Configuration
# ============================================================

SONAR_URL = "https://sonarcloud.io"
SONAR_TOKEN = os.environ["SONAR_TOKEN"]
SONAR_PROJECT_KEY = os.environ["SONAR_PROJECT_KEY"]

GITHUB_TOKEN = os.environ["GITHUB_TOKEN"]
REPOSITORY = os.environ["GITHUB_REPOSITORY"]

GITHUB_API = f"https://api.github.com/repos/{REPOSITORY}"

PAGE_SIZE = 500
MAX_SONAR_RESULTS = 10000
MAX_ANALYSIS_WAIT = 600
POLL_INTERVAL = 10

REPORT_PATH = Path(".sonarqube/out/.sonar/report-task.txt")

SONAR_HEADERS = {
    "Authorization": f"Bearer {SONAR_TOKEN}"
}

GITHUB_HEADERS = {
    "Authorization": f"Bearer {GITHUB_TOKEN}",
    "Accept": "application/vnd.github+json",
    "X-GitHub-Api-Version": "2022-11-28"
}


# ============================================================
# HTTP Session with retries
# ============================================================

session = requests.Session()

retry_strategy = Retry(
    total=5,
    backoff_factor=2,
    status_forcelist=[429, 500, 502, 503, 504],
    allowed_methods=["GET", "POST", "PATCH"],
    respect_retry_after_header=True
)

adapter = HTTPAdapter(max_retries=retry_strategy)

session.mount("https://", adapter)


# ============================================================
# API Helpers
# ============================================================

def sonar_get(endpoint, params=None):

    response = session.get(
        f"{SONAR_URL}{endpoint}",
        headers=SONAR_HEADERS,
        params=params,
        timeout=60
    )

    response.raise_for_status()

    return response.json()


def github_request(method, endpoint, **kwargs):

    response = session.request(
        method,
        f"{GITHUB_API}{endpoint}",
        headers=GITHUB_HEADERS,
        timeout=60,
        **kwargs
    )

    response.raise_for_status()

    return response.json()


# ============================================================
# Wait for SonarQube Analysis
# ============================================================

def wait_for_analysis():

    if not REPORT_PATH.exists():

        raise FileNotFoundError(
            f"SonarQube report not found: {REPORT_PATH}"
        )

    with REPORT_PATH.open(encoding="utf-8") as file:

        properties = dict(
            line.strip().split("=", 1)
            for line in file
            if "=" in line
        )

    task_id = properties.get("ceTaskId")

    if not task_id:

        raise RuntimeError(
            "ceTaskId was not found in SonarQube report."
        )

    elapsed = 0

    while elapsed < MAX_ANALYSIS_WAIT:

        data = sonar_get(
            "/api/ce/task",
            {"id": task_id}
        )

        task = data["task"]
        status = task["status"]

        print(f"SonarQube task status: {status}")

        if status == "SUCCESS":

            print("SonarQube analysis completed.")

            return task.get("analysisId")

        if status in ("FAILED", "CANCELED"):

            raise RuntimeError(
                f"SonarQube analysis failed: {status}"
            )

        time.sleep(POLL_INTERVAL)
        elapsed += POLL_INTERVAL

    raise TimeoutError(
        "SonarQube analysis timed out."
    )


# ============================================================
# SonarQube Pagination
# ============================================================

def get_paginated_sonar_results(endpoint, params, field):

    results = []
    page = 1
    total = None

    while True:

        query = {
            **params,
            "p": page,
            "ps": PAGE_SIZE
        }

        data = sonar_get(endpoint, query)

        batch = data.get(field, [])
        paging = data.get("paging", {})

        if total is None:
            total = paging.get("total")

            if total is not None and total > MAX_SONAR_RESULTS:
                raise RuntimeError(
                    f"SonarQube returned {total} results. "
                    "The API result limit requires date-based "
                    "partitioning before safe synchronization."
                )

        results.extend(batch)

        print(
            f"{endpoint}: page {page}, "
            f"received {len(batch)}"
        )

        if not batch:
            break

        if total is not None:

            if len(results) >= total:
                break

        elif len(batch) < PAGE_SIZE:
            break

        page += 1

    return results


# ============================================================
# Get Regular SonarQube Issues
# ============================================================

def get_sonar_issues(resolved):

    return get_paginated_sonar_results(
        "/api/issues/search",
        {
            "componentKeys": SONAR_PROJECT_KEY,
            "resolved": str(resolved).lower()
        },
        "issues"
    )


# ============================================================
# Get ALL Security Hotspots
# ============================================================

def get_sonar_hotspots():

    # No status filter: retrieve all available hotspot statuses.

    return get_paginated_sonar_results(
        "/api/hotspots/search",
        {
            "projectKey": SONAR_PROJECT_KEY
        },
        "hotspots"
    )


# ============================================================
# Get All GitHub Issues
# ============================================================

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

        raw_count = len(batch)

        # Remove Pull Requests without affecting pagination.
        filtered = [
            item for item in batch
            if "pull_request" not in item
        ]

        results.extend(filtered)

        if raw_count < 100:
            break

        page += 1

    return results


# ============================================================
# Finding Identity
# ============================================================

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
        if is_hotspot
        else "No description provided"
    )

    finding_type = (
        "SECURITY_HOTSPOT"
        if is_hotspot
        else finding.get("type", "UNKNOWN")
    )

    severity = (
        finding.get("vulnerabilityProbability", "UNKNOWN")
        if is_hotspot
        else finding.get("severity", "UNKNOWN")
    )

    status = finding.get("status", "UNKNOWN")
    resolution = finding.get("resolution") or "N/A"

    component = finding.get("component", "Unknown")
    line = finding.get("line", "N/A")
    rule = finding.get("rule", "N/A")

    title = f"[SonarQube] [{finding_type}] {message}"
    title = title[:250]

    sonar_link = (
        "https://sonarcloud.io/project/issues"
        f"?id={quote(SONAR_PROJECT_KEY, safe='')}"
        f"&issues={quote(original_key, safe='')}"
    )

    body = f"""<!-- sonar-finding-key: {key} -->

## SonarQube Finding

| Property | Value |
|---|---|
| Type | {finding_type} |
| Severity / Probability | {severity} |
| Status | {status} |
| Resolution | {resolution} |
| Rule | {rule} |
| Component | {component} |
| Line | {line} |

### Description

{message}

### Original SonarQube Finding

[Open in SonarQube Cloud]({sonar_link})

---

*Automatically synchronized from SonarQube Cloud.*
"""

    return key, title, body


# ============================================================
# Determine Resolution
# ============================================================

def is_resolved_hotspot(hotspot):

    return (
        hotspot.get("status") == "REVIEWED"
        and hotspot.get("resolution") in ("SAFE", "FIXED")
    )


# ============================================================
# Update or Create GitHub Issue
# ============================================================

def synchronize_finding(finding, existing, is_hotspot=False):

    key, title, body = build_finding(
        finding,
        is_hotspot
    )

    old_issue = existing.get(key)

    if old_issue:

        if (
            old_issue.get("title") == title
            and old_issue.get("body") == body
            and old_issue.get("state") == "open"
        ):

            print(
                f"Unchanged: #{old_issue['number']}"
            )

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

        existing[key] = updated

        print(
            f"Updated / reopened issue #{updated['number']}"
        )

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

        print(
            f"Created issue #{created['number']}"
        )


# ============================================================
# Close Resolved GitHub Issues
# ============================================================

def close_resolved_finding(finding, existing, is_hotspot=False):

    key, title, body = build_finding(
        finding,
        is_hotspot
    )

    old_issue = existing.get(key)

    # Do not create new GitHub issues for already-resolved findings.
    if not old_issue:
        return

    if (
        old_issue.get("state") == "closed"
        and old_issue.get("title") == title
        and old_issue.get("body") == body
    ):

        print(
            f"Already closed: #{old_issue['number']}"
        )

        return

    updated = github_request(
        "PATCH",
        f"/issues/{old_issue['number']}",
        json={
            "title": title,
            "body": body,
            "state": "closed",
            "state_reason": "completed"
        }
    )

    existing[key] = updated

    print(
        f"Closed resolved issue #{updated['number']}"
    )


# ============================================================
# Main Synchronization
# ============================================================

def main():

    print("Starting SonarQube synchronization...")

    wait_for_analysis()

    # Retrieve both active and resolved regular findings.
    active_issues = get_sonar_issues(False)
    resolved_issues = get_sonar_issues(True)

    # Retrieve all security hotspot statuses.
    hotspots = get_sonar_hotspots()

    github_issues = get_github_issues()

    existing = {}

    for issue in github_issues:

        key = get_sonar_marker(issue.get("body"))

        if key:
            existing.setdefault(key, issue)

    print("--------------------------------")
    print(f"Active issues: {len(active_issues)}")
    print(f"Resolved issues: {len(resolved_issues)}")
    print(f"Security hotspots: {len(hotspots)}")
    print(f"GitHub findings: {len(existing)}")
    print("--------------------------------")

    # Synchronize active regular issues.
    for finding in active_issues:

        synchronize_finding(
            finding,
            existing
        )

    # Close resolved regular issues.
    for finding in resolved_issues:

        close_resolved_finding(
            finding,
            existing
        )

    # Synchronize all hotspots, including reviewed ones.
    for hotspot in hotspots:

        if is_resolved_hotspot(hotspot):

            close_resolved_finding(
                hotspot,
                existing,
                is_hotspot=True
            )

        else:

            synchronize_finding(
                hotspot,
                existing,
                is_hotspot=True
            )

    print("--------------------------------")
    print("Synchronization completed successfully.")


if __name__ == "__main__":
    main()
