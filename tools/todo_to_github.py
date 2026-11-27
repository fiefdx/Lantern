#!/usr/bin/env python3
"""Push the tasks built by tools/todo_from_docs.py into GitHub issues + Project V2.

Idempotent: existing labels/milestones/issues are reused, and created issues are
remembered in <out>/state.json so a re-run does not duplicate anything.

    python tools/todo_to_github.py --dry-run            # show what would happen
    python tools/todo_to_github.py --only M0            # one milestone
    python tools/todo_to_github.py                      # everything
"""
import argparse
import json
import os
import subprocess
import sys
import time
from pathlib import Path

AREA_LABELS = {
    "area/UI": ("1d76ba", "User interface: windows, controls, drawing"),
    "area/Core": ("5319e7", "Domain model and chat engine"),
    "area/Net": ("0e8a16", "Transport, wire protocol, Bluetooth"),
    "area/Data": ("bfd4f2", "Persistence: rooms.json, DTOs"),
    "area/QA": ("fbca04", "Tests and test sheets"),
    "area/Ops": ("006b75", "Build, repo, release, docs plumbing"),
    "area/Docs": ("0075ca", "Written notes and documentation"),
}

GH = os.environ.get("GH", "gh")


def run(args, input_text=None, tries=4):
    """Run gh, retrying politely on rate limits. Returns (ok, stdout, stderr)."""
    for attempt in range(tries):
        p = subprocess.run(args, input=input_text, capture_output=True, text=True,
                           encoding="utf-8", errors="replace")
        if p.returncode == 0:
            return True, p.stdout.strip(), p.stderr.strip()
        blob = (p.stderr or "") + (p.stdout or "")
        if any(k in blob for k in ("rate limit", "secondary rate limit", "abuse", "403", "502", "503")) \
                and "not found" not in blob and "already exists" not in blob:
            wait = 8 * (attempt + 1)
            print(f"    ! retried in {wait}s: {blob.strip()[:120]}")
            time.sleep(wait)
            continue
        return False, p.stdout.strip(), p.stderr.strip()
    return False, "", "gave up"


def gh_api(path, method="GET", payload=None):
    args = [GH, "api", path, "--method", method]
    if payload is not None:
        args += ["--input", "-"]
        return run(args, json.dumps(payload))
    return run(args)


def ensure_labels(repo, dry):
    ok_all = True
    for name, (color, desc) in AREA_LABELS.items():
        good, out, err = gh_api(f"repos/{repo}/labels/{name.replace('/', '%2F')}")
        if good:
            continue
        if dry:
            print(f"  would create label {name}")
            continue
        good, out, err = gh_api(f"repos/{repo}/labels", "POST",
                                {"name": name, "color": color, "description": desc})
        if good:
            print(f"  label + {name}")
        elif "already exists" in (err + out):
            print(f"  label = {name} (exists)")
        else:
            print(f"  label FAILED {name}: {err[:200]}")
            ok_all = False
        time.sleep(0.2)
    return ok_all


def existing_milestones(repo):
    good, out, err = run([GH, "api", f"repos/{repo}/milestones?state=all&per_page=100",
                          "--jq", ".[] | .title + \"\\t\" + (.number|tostring)"])
    m = {}
    if good:
        for ln in out.splitlines():
            if "\t" in ln:
                t, n = ln.split("\t", 1)
                m[t] = int(n)
    return m


def ensure_milestones(repo, ms, dry):
    have = existing_milestones(repo)
    numbers = {}
    for m in ms:
        if m["title"] in have:
            numbers[m["title"]] = have[m["title"]]
            print(f"  milestone = {m['title']} (#{have[m['title']]})")
            continue
        if dry:
            print(f"  would create milestone {m['title']}")
            continue
        good, out, err = gh_api(f"repos/{repo}/milestones", "POST",
                                {"title": m["title"], "description": m["description"], "state": "open"})
        if good:
            numbers[m["title"]] = json.loads(out)["number"]
            print(f"  milestone + {m['title']} (#{numbers[m['title']]})")
        else:
            print(f"  milestone FAILED {m['title']}: {err[:200]}")
        time.sleep(0.2)
    return numbers


def find_existing_issues(repo):
    """title -> number, for the (rare) case where state.json was lost."""
    good, out, err = run([GH, "api", f"repos/{repo}/issues?state=all&per_page=100&page=1",
                          "--jq", ".[] | select(.pull_request == null) | .title + \"\\t\" + (.number|tostring)"])
    pages = 1
    m = {}
    if not good:
        return m
    for ln in out.splitlines():
        if "\t" in ln:
            t, n = ln.rsplit("\t", 1)
            m[t] = int(n)
    return m


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--repo", default="fiefdx/Lantern")
    ap.add_argument("--project", default="2", help="Project V2 number under --owner")
    ap.add_argument("--owner", default="fiefdx")
    ap.add_argument("--dir", default=str(Path.home() / ".lantern-todo"))
    ap.add_argument("--only", action="append", help="only these milestones, e.g. --only M0 --only M1")
    ap.add_argument("--limit", type=int, default=0, help="stop after N issues (this run)")
    ap.add_argument("--dry-run", action="store_true")
    a = ap.parse_args()

    d = Path(a.dir)
    manifest = json.loads((d / "manifest.json").read_text(encoding="utf-8"))
    ms = json.loads((d / "milestones.json").read_text(encoding="utf-8"))
    state_file = d / "state.json"
    state = json.loads(state_file.read_text(encoding="utf-8")) if state_file.exists() else {}

    todo = [m for m in manifest if not a.only or m["milestone"] in a.only]
    print(f"{len(todo)} of {len(manifest)} issues in scope; {len(state)} already recorded")

    if not a.dry_run:
        print("Labels:")
        ensure_labels(a.repo, a.dry_run)
    print("Milestones:")
    mile_numbers = ensure_milestones(a.repo, ms, a.dry_run)
    if a.dry_run:
        for m in todo:
            print(f"  would create {m['milestone']} {m['task']:<8} [{m['state']:<6}] "
                  f"{m['title'].encode('ascii', 'replace').decode()}")
        return

    print("Issues:")
    by_title = None
    done_now = 0
    for m in todo:
        if m["task"] in state:
            print(f"  = {m['task']} already #{state[m['task']]['number']}")
            continue
        if by_title is None:
            by_title = find_existing_issues(a.repo)
        if m["title"] in by_title:
            num = by_title[m["title"]]
            state[m["task"]] = {"number": num, "url": f"https://github.com/{a.repo}/issues/{num}",
                                "state": "unknown", "title": m["title"]}
            print(f"  = {m['task']} found existing #{num}")
            continue

        payload = {"title": m["title"],
                   "body": Path(m["body_file"]).read_text(encoding="utf-8"),
                   "labels": m["labels"]}
        mn = mile_numbers.get(m["milestone_title"])
        if mn:
            payload["milestone"] = mn
        good, out, err = gh_api(f"repos/{a.repo}/issues", "POST", payload)
        if not good:
            print(f"  ! {m['task']} CREATE FAILED: {err[:300]}")
            continue
        issue = json.loads(out)
        rec = {"number": issue["number"], "url": issue["html_url"], "node_id": issue.get("node_id"),
               "state": "open", "title": m["title"], "milestone": m["milestone"]}
        done = [m["task"], issue["number"], issue["html_url"]]

        # board first, then close, so the Status automation sees the close
        # The project auto-adds issues from its linked repository, so most of these
        # calls arrive after GitHub got there first; that is success, not a failure.
        good, out, err = run([GH, "project", "item-add", a.project, "--owner", a.owner,
                              "--url", issue["html_url"]])
        if good:
            rec["project"] = "added"
        elif "already exists" in (err + out):
            rec["project"] = "present"
        else:
            rec["project"] = f"failed: {err[:120]}"
            print(f"  ! {m['task']} project add failed: {err[:200]}")

        if m["state"] == "closed":
            good, out, err = gh_api(f"repos/{a.repo}/issues/{issue['number']}", "PATCH", {"state": "closed"})
            rec["state"] = "closed" if good else "open"
            if not good:
                print(f"  ! {m['task']} close failed: {err[:200]}")

        state[m["task"]] = rec
        state_file.write_text(json.dumps(state, ensure_ascii=False, indent=1), encoding="utf-8")
        done_now += 1
        print(f"  + {m['milestone']} {m['task']:<8} #{issue['number']:<4} {rec['state']:<6} "
              f"{m['title'][:70].encode('ascii', 'replace').decode()}")
        time.sleep(0.4)
        if a.limit and done_now >= a.limit:
            print(f"  (--limit {a.limit} reached)")
            break
    print(f"created/recorded {done_now}; state in {state_file}")


main()
