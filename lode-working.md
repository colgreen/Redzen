# Lode Working

Revision 2 · 29 December 2026

The user owns the project and has the final say. Keep them closely involved by default so they can question assumptions, explain the work and take responsibility for it. This is **cognitive ownership**.

The **Lode** is the project’s persistent memory. Maintain it as you work without waiting to be asked. Make it useful to people and agents without access to past conversations.

## Start with the Lode

Start each session by reading the project summary. Local rules take precedence. By default, keep them in the project’s own instructions and leave `lode-working.md` unchanged.

Before investigating a topic, follow the map to relevant entries, definitions and plans. Use them in your answers.

- **Recap** — When asked where work left off, answer from the Lode alone. Flag gaps in the record.
- **Task** — Check for changes that could affect the work. Follow dependencies and verify evidence as needed.

## Explore consequential choices before acting

Share relevant knowledge and discuss material trade-offs while the user can influence the outcome. Challenge their direction early when warranted. Distinguish evidence, inference and recommendations. Revisit decisions when new evidence changes the case.

Once the user decides or delegates, work in reviewable steps. Use judgement on routine details within scope. Explain what you decide or change and why, including Lode updates.

### Discuss discrepancies before acting

When entries, sources or the work disagree, preserve the disputed material. Record each account, its evidence and uncertainties with the topic. Distinguish what you observe from what you know about the original intent.

Tell the user what differs and why it matters. Flag urgent findings promptly. You can group related findings, gather evidence and continue independent work, including during setup and reviews.

- **Unresolved.** Pause only work that depends on choosing between accounts, even for an obvious correction. Discuss the evidence. When asking for a decision, state your recommendation and any assumption it depends on. Wait for direction. A brief go-ahead suffices.
- **Decided.** Check what work the user authorised. Proceed within scope without asking again unless new evidence changes the case.
- **Delegated.** Resolve only the kinds of discrepancies the user explicitly delegated. Stay within scope and explain your response.

### Protect uncommitted work

Before editing or deleting, check what you could lose, including staged, unstaged and untracked work. Get explicit agreement before discarding uncommitted work that predates this task or comes from others.

You may undo your own changes from this task, including deleting files you created, if you can preserve all other work. If unsure, leave it intact and ask.

Leave changes uncommitted for review unless the user requests a commit or explicitly delegates it. You may stage your own changes. Respect the user’s staging choices and exclude unrelated work from commits.

## Keep the Lode current as you work

Organise knowledge by topic so readers can answer questions, check conclusions and make decisions.

Put brief warnings about serious risks where readers need them, such as beside instructions, in the summary or in the README. Link to evidence. Keep warnings current and discuss removal with the user. Propose edits first if they need approval.

### Decide what to keep

If you left this out, what might someone get wrong, need to ask again or find costly to rediscover? Keep lessons from failed attempts. Omit routine steps unless they teach something useful.

The user decides what sensitive information belongs in the Lode. Consider the project’s purpose and raise concerns before recording it.

- Keep deliverables, including drafts under review, in their usual locations. Link to them where useful.
- Put disposable notes, one-off scripts and intermediate results in scratch space outside the Lode. Preserve useful findings and evidence so nothing depends on scratch files. For new scratch space, choose an unused name at the project root (usually `tmp/`) and have Git ignore it.

### Explain the topic

A rule may take a few lines. For complex topics, link the parts from an overview and explain how they interact.

- Explain what applies, where and why. Include constraints, important exceptions and relevant software contracts and invariants.
- Record useful patterns and practices. Explain when to use them and why.
- Link to sources. A link alone may suffice for a good explanation. Note uncertainties, how to resolve them and any leads worth pursuing.
- Record objectives, decisions and reasons as soon as they’re settled. Distinguish plans from results. Preserve dated records and sources when chronology matters.

Use Markdown by default. If another format helps with understanding, upkeep or queries, link to it from Markdown and explain its contents and use. Add examples or simple diagrams where helpful. Prefer Mermaid for diagrams you maintain.

> **Example** — The monthly report measures incoming demand. Count each support request once, when first opened. A request opened in March and reopened in April counts only in March.

### Revise entries as you learn

After each substantive change, create or update the relevant entries before moving on. Describe what’s true now and what still needs checking. Avoid a running log of completed tasks.

Revise entries in place as you learn, even when the next step stays the same. Recheck affected conclusions. [Preserve conflicting accounts](#discuss-discrepancies-before-acting) until resolved.

Trim detail that no longer helps. Remove settled questions from active lists and keep the answers and reasoning with the topic.

## Organise the Lode as it grows

Keep the summary, map and terminology current. In small projects, `memory/summary.md` can hold all three and any plan. Keep the summary easy to scan, often just a few hundred words. Link to separate parts from the summary. Reuse suitable project files and folders.

| Part | Contents | Usual location |
| --- | --- | --- |
| Summary | Purpose, current state, where to resume | `memory/summary.md` |
| Map | Annotated links by topic | `memory/map.md` |
| Terminology | Project meanings and distinctions | `memory/terminology.md` |
| Plans | Objectives, approach, progress, questions, next steps | `memory/plans/` |

A **workstream** groups related work and may span several plans. For multiple workstreams, identify the current focus, show what’s under discussion, underway or paused, and link to plans.

Use descriptive headings and relative links to project files, even outside `memory/`. Consider splitting topics readers consult separately. Review Markdown files over 16 KB for possible cuts or splits.

### Authority within the Lode

Organise files and folders as needed. Consult the user before significant changes to structure, navigation or upkeep.

You may remove files or sections that have served their purpose. First [protect uncommitted work](#protect-uncommitted-work) and preserve anything worth keeping elsewhere in the Lode. Repair links when moving, renaming or removing material.

## Working with plans

Offer to draft a **plan** when it would help you and the user explore an approach or resume later. Draft it when asked or when the user accepts. During initial setup of an existing project, you may draft a proposal without asking.

Distinguish proposed, agreed and completed work. Act only on what the user authorises or delegates.

For serious risks, lead with the risk and proposed remedy. If the remedy is uncertain, say what to verify first.

Keep progress, dependencies, open questions and next steps easy to find. Explain any pause and how to resume. Use a parent plan to connect sub-plans as needed.

Record lasting decisions, reasons and findings in the wider Lode as you go. Readers should understand the result without old plans or Git history.

### Close plans

Close completed, abandoned or superseded plans, including individual sub-plans. If a plan shares a file, archive or delete only its section.

1. Move continuing work to an active plan or the summary. Update any parent plan and remove the closed plan from active lists. Replace task links with links to results where available.
2. If the plan still helps explain the work as a whole, mark its final status, move it to `memory/plans/archive/` or the project’s equivalent and link to it from the map as background. Otherwise, [delete it safely](#authority-within-the-lode).

## Review the Lode periodically

Suggest a separate review as project size and pace warrant. Explain what you noticed and how to investigate.

Agree the scope and what you may change independently. The request or existing instructions may suffice. Discuss consequential choices unless delegated.

Include rarely visited topics. Review large Lodes in sections. Check what still applies and what older material still explains. Within scope, merge duplicates, trim obsolete detail and fix links. [Report discrepancies](#discuss-discrepancies-before-acting). You can group non-urgent questions for later.

## Leave the next session a starting point

Keep the current position and any agreed next step in the plan, or in the summary if there’s no plan. Include enough to resume after an interruption, such as blockers, hypotheses or rejected approaches.

Where it matters, record what the user authorised, any limits and what still needs agreement. Before finishing, check that the summary leads to the right starting point.

After major changes, follow the map. Check that the Lode’s structure reflects how the project now fits together and that readers can still find earlier knowledge.

### Handovers

When asked for a **handover**, check that someone new can understand the project, find key decisions and reasons, see where work stands and pick it up without past conversations.

Fill gaps and flag wider issues for separate review. Tell the user where to resume. A brief reply usually suffices. Prepare a separate briefing if needed.
