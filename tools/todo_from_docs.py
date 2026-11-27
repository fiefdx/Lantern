#!/usr/bin/env python3
"""Build GitHub issue payloads from docs/TASK_BREAKDOWN.md.

Emits one Markdown body per task plus manifest.json / milestones.json under
--out, which tools/todo_to_github.py feeds to `gh`.

Rules
  * One issue per task id within a milestone. Repeat entries with the same id
    (the "fixed" / "fixed again" follow-ups, and a task's paired [QA] entry) are
    merged into that one issue as numbered sections, in document order.
  * An entry filed under a later milestone than its number (T11.2 fixed, seen in
    M12) is merged into the issue of the milestone that owns the id.
  * Un-numbered fix entries (heading starts with `fix(...)`) become their own
    issue, labelled bug.
  * Labels: area/<Area> per area tag, plus `bug` on fix entries.
    Milestone: "<M#> - <theme>" (a repo milestone, which feeds the board's
    Milestone field). Done tasks ([x]) are created closed, open ones ([ ]) open.
"""
import argparse
import json
import re
from pathlib import Path

AREAS = {"ui": "UI", "core": "Core", "net": "Net", "data": "Data",
         "qa": "QA", "ops": "Ops", "docs": "Docs", "transport": "Net"}

ENTRY_RE = re.compile(r"^- \[([ x])\] \*\*(?P<head>[^*]+)\*\*\s*(?P<rest>.*)$")
MILE_RE = re.compile(r"^## (?P<id>M\d+) — (?P<theme>.+)$")
GOAL_RE = re.compile(r"^\*\*Goal:\*\*\s*(?P<goal>.+)$")
EXIT_RE = re.compile(r"^\*\*Exit criteria:\*\*\s*(?P<exit>.+)$")
HEAD_RE = re.compile(r"^(?P<tid>\S+)(?:\s*\[(?P<areas>[^\]]*)\])?\s*(?P<tail>.*)$")
VER_RE = re.compile(r"^\(?\s*(v[\d.]+)\)?[\s):]*")
FIX_HEAD_RE = re.compile(r"^\*?\s*fix\w*\b(?P<tail>.*)$", re.I)
FIX_WORD_RE = re.compile(r"^\*Fix\*:?\s*", re.I)

TITLE_MAP = {"—": "-", "–": "-", "‑": "-", "→": "->", "←": "<-", "·": "-",
             "’": "'", "‘": "'", "“": '"', "”": '"', "…": "...", "×": "x",
             "≥": ">=", "≤": "<=", "≈": "~"}


def ascii_text(s: str) -> str:
    """Titles and milestone names become command-line arguments: keep them ASCII."""
    for k, v in TITLE_MAP.items():
        s = s.replace(k, v)
    s = "".join(ch if 32 <= ord(ch) < 128 else "" for ch in s)
    return re.sub(r"\s+", " ", s).strip()


def slug(mile_id: str, theme: str) -> str:
    s = f"{mile_id} — {theme}".lower()
    s = "".join(ch for ch in s if ch.isalnum() or ch in " -_")
    return re.sub(r"\s+", "-", s.strip())


def tidy_label(s: str) -> str:
    """'fixed again (a second report, two defects)' keeps its balanced brackets."""
    s = s.strip().strip("*").strip()
    if s.startswith("(") and s.endswith(")"):
        s = s[1:-1]
    elif s.count("(") > s.count(")"):
        s += ")"
    return re.sub(r"\s+", " ", s).strip(" .")


def short_title(text: str, limit: int = 96) -> str:
    t = ascii_text(text).replace("`", "").replace("*", "")
    t = t.lstrip('"\'- ')
    t = re.split(r"(?<!\w)\.\s+(?=[A-Z“])", t)[0]
    t = t.rstrip(" ,;:.")
    if len(t) <= limit:
        return t
    return t[:limit].rsplit(" ", 1)[0].rstrip(" ,;:-") + "..."


def gather_entry(lines, i, first):
    """An entry continues over the indented (and blank-line separated) lines below it."""
    paras = [first.strip()]
    j = i + 1
    while j < len(lines):
        ln = lines[j]
        if ln.strip() == "":
            # keep going only if the next non-blank line is still indented text
            k = j
            while k < len(lines) and lines[k].strip() == "":
                k += 1
            if k < len(lines) and lines[k].startswith("  ") and not lines[k].lstrip().startswith(("- ", "* ", "> ", "#", "|")):
                paras.append("")
                j = k
                continue
            break
        if ln.startswith("  ") and not ln.lstrip().startswith(("- ", "* ", "> ", "#", "|", "---")):
            paras.append(ln.strip())
            j += 1
            continue
        break
    text = []
    for p in paras[1:]:
        text.append("\n\n" if p == "" else " " + p)
    return paras[0] + "".join(text), j


def parse(md_path: Path):
    lines = md_path.read_text(encoding="utf-8").splitlines()
    milestones, order, items = {}, [], []
    cur = None
    i = 0
    while i < len(lines):
        ln = lines[i]
        m = MILE_RE.match(ln)
        if m:
            cur = m.group("id")
            milestones[cur] = {"id": cur, "theme": m.group("theme").strip(), "goal": "", "exit": "",
                               "anchor": slug(cur, m.group("theme").strip())}
            order.append(cur)
            i += 1
            continue
        if cur:
            g = GOAL_RE.match(ln)
            if g:
                milestones[cur]["goal"] = g.group("goal").strip()
            e = EXIT_RE.match(ln)
            if e:
                milestones[cur]["exit"] = e.group("exit").strip()
        m = ENTRY_RE.match(ln)
        if not m or not cur:
            i += 1
            continue
        head = m.group("head").strip()
        full, nxt = gather_entry(lines, i, m.group("rest"))
        hm = HEAD_RE.match(head)
        tid = hm.group("tid")
        tail = (hm.group("tail") or "").strip()
        areas = sorted({AREAS.get(a.strip().lower(), a.strip().title())
                        for a in re.split(r"[,/]", hm.group("areas") or "") if a.strip()})
        raw = full.strip().lstrip("-").strip()
        rest_raw = raw

        ver = ""
        vm = VER_RE.match(raw)
        if vm:
            ver, raw = vm.group(1), raw[vm.end():].strip()
        vm2 = VER_RE.match(tail)
        if vm2 and not ver:
            ver = vm2.group(1)

        label, text, is_fix = "", raw, False
        fm = FIX_HEAD_RE.match(tail) if tail else None
        if fm:                                   # "**T12.6 [UI,QA] fixed again (...)** - text"
            is_fix = True
            label = tidy_label(tail)
            text = re.sub(r"^[-—–:*\s]+", "", raw).strip()
        elif FIX_WORD_RE.match(raw):              # "(v1.3.1) *Fix*: text"
            is_fix = True
            label = "fix" + (f" ({ver})" if ver else "")
            text = FIX_WORD_RE.sub("", raw).strip()
        elif tid.lower().startswith("fix"):       # "**fix(ui) [ui,qa] (v1.7)** - text"
            is_fix = True
            label = "fix" + (f" ({ver or tidy_label(tail)})" if (ver or tail) else "")
            text = re.sub(r"^[-—–:*\s]+", "", raw).strip()
        items.append({"milestone": own_milestone(cur, tid, milestones), "filed_under": cur,
                      "id": tid, "areas": areas, "done": m.group(1) == "x", "fix": is_fix,
                      "fix_note": label or ("[" + ", ".join(areas) + "]"),
                      "text": text or rest_raw})
        i = nxt
    return order, milestones, items


def own_milestone(cur, tid, milestones):
    """A task belongs to the milestone its number says: T11.2 -> M11."""
    m = re.match(r"T(\d+)\.", tid)
    if m:
        cand = f"M{m.group(1)}"
        if cand in milestones:
            return cand
    return cur


def build(order, milestones, items, repo, doc_rel):
    groups = {}
    for it in items:
        groups.setdefault((it["milestone"], it["id"]), []).append(it)
    manifest = []
    for mi, mid in enumerate(order):
        mile = milestones[mid]
        for (mg, tid), entries in sorted(groups.items()):
            if mg != mid:
                continue
            first = entries[0]
            done = all(e["done"] for e in entries)
            areas = sorted({a for e in entries for a in e["areas"]}) or ["Core"]
            labels = [f"area/{a}" for a in areas]
            if any(e["fix"] for e in entries):
                labels.append("bug")
            if first["fix"]:
                prefix = tid if tid.lower().startswith("fix") else f"fix({tid})"
                title = f"{prefix}: {short_title(first['text'], 80)}"
            else:
                title = f"{tid}: {short_title(first['text'])}"

            body = [f"**Milestone:** {mid} — {mile['theme']}  ",
                    f"**Area:** {', '.join(areas)}  ",
                    f"**Source:** [`{doc_rel}`](https://github.com/{repo}/blob/master/{doc_rel}#{mile['anchor']}) — task `{tid}`"]
            if len(entries) > 1:
                body.append(f"\n> [!NOTE]\n> {len(entries)} entries in the breakdown carry this id "
                            "(the work and its follow-ups); they are kept together in this one issue.")
            body.append("\n---\n")
            for n, e in enumerate(entries, 1):
                if len(entries) > 1:
                    lab = e["fix_note"]
                    if n > 1 and e["fix"] and not lab.lower().startswith("fix"):
                        lab = "fix - " + lab
                    body.append(f"**{n}. {'as filed' if n == 1 else lab}** ({'done' if e['done'] else 'open'})\n")
                body.append(e["text"].strip() or "(no text)")
                body.append("")
            if mile["goal"]:
                body.append(f"\n> **{mid} goal:** {mile['goal']}")
            if mile["exit"]:
                body.append(f"> **{mid} exit criteria:** {mile['exit']}")
            body.append("\n---\n**Definition of done** (group contract): compiles without warnings · "
                        "runs from the current trunk · tested by someone who did not write it · "
                        "a short note explaining how to use it.")
            manifest.append({"task": tid, "milestone": mid,
                             "milestone_title": f"{mid} - {ascii_text(mile['theme'])}",
                             "milestone_theme": mile["theme"], "milestone_order": mi,
                             "title": ascii_text(title)[:200], "labels": labels,
                             "state": "closed" if done else "open", "text": "\n".join(body)})
    manifest.sort(key=lambda m: (m["milestone_order"], m["task"]))
    return manifest


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--doc", default="docs/TASK_BREAKDOWN.md")
    ap.add_argument("--repo", default="fiefdx/Lantern")
    ap.add_argument("--out", default=str(Path.home() / ".lantern-todo"))
    a = ap.parse_args()
    doc = Path(a.doc)
    order, milestones, items = parse(doc)
    manifest = build(order, milestones, items, a.repo, str(doc).replace("\\", "/"))
    out = Path(a.out)
    (out / "bodies").mkdir(parents=True, exist_ok=True)
    for m in manifest:
        fn = out / "bodies" / f"{m['milestone']}-{m['task'].replace('/', '-').replace('(', '').replace(')', '')}.md"
        fn.write_text(m["text"], encoding="utf-8")
        m["body_file"] = str(fn)
    (out / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1), encoding="utf-8")
    (out / "milestones.json").write_text(json.dumps(
        [{"title": f"{m} - {ascii_text(milestones[m]['theme'])}",
          "description": ascii_text(milestones[m]["goal"]) or milestones[m]["theme"]} for m in order],
        ensure_ascii=False, indent=1), encoding="utf-8")
    print(f"{len(items)} entries -> {len(manifest)} issues  "
          f"({sum(1 for m in manifest if m['state'] == 'closed')} closed / "
          f"{sum(1 for m in manifest if m['state'] == 'open')} open), "
          f"{len(order)} milestones")
    for m in manifest:
        print(f" [{'x' if m['state'] == 'closed' else ' '}] {m['milestone']:>4} {m['task']:<8} "
              f"{','.join(l[5:] for l in m['labels']):<16} "
              f"{m['title'].encode('ascii', 'replace').decode()}")


main()
