---
title: Interactive guide with screenshots — plan and brief
audience: business
reviewed: 2026-11-26
---

# Interactive guide with screenshots — plan and brief

> **Status: planned, not started.** This file is the brief for the future task. Nothing in it is built yet.
>
> **Instruction to whoever picks this up (a developer or an AI assistant):** **before building anything, ask the person who owns the task to supply the screenshots listed in [section 5](#5-screenshot-shot-list)** (use the message in [section 8](#8-what-to-ask-the-owner-first)). Do **not** invent, mock up or generate screenshots, and do not start the HTML until at least the priority-1 screenshots exist or the owner has explicitly agreed to work with placeholders.

## 1. Goal

An **interactive HTML guide** that shows, with real screenshots, **what is on each screen, what can be clicked, what happens when you click it, and how the process flows** — separately for each role. It complements the Markdown guides in [`../help/`](../help/): the Markdown says it in words, the interactive guide shows it.

It is for people who use the application rarely (a requester once in several years) and for the people who learn the processing, so it must be self-explanatory without training.

## 2. What it contains

For **each role** (Requester, Approver, Processor, Administrator) one guide made of **flows**:

| Element | Description |
|---------|-------------|
| **Flow** | A task, e.g. "Request a card". A sequence of steps (screens) with *Previous / Next* and a progress indicator |
| **Step** | One screenshot with a title, a short text ("what you see / what to do") and **numbered hotspots** |
| **Hotspot** | A rectangle on the screenshot. On hover or click it shows a bubble: *what this element is*, *what happens when you click it*, and where it leads (e.g. "→ step 4") |
| **Process map** | A diagram of the whole process (requester → approver → e-commerce approver → Card Office check → bank → card issued), with the current role's steps highlighted and each box linking to the matching step |
| **Status & colour legend** | The statuses, the road-of-request bubbles and the register colours, as in [`../business/statuses.md`](../business/statuses.md) |

## 3. Rules the guide must follow

1. **One audience per guide.** The requester guide shows only requester screens and talks only about requester actions. It never shows the register of all requests, the processing panel or user administration. The same rules as for [`../help/`](../help/) (see [`../../AI/Skills/documentation-upkeep.md`](../../AI/Skills/documentation-upkeep.md), section 3).
2. **Screenshots are taken as the role** that the guide is for (the same page looks different for a requester, an approver and a processor).
3. **The text comes from the existing documentation** ([`../help/<audience>.md`](../help/) and [`../business/`](../business/)); do not write a second version of the rules. If the guide needs a sentence the documentation does not have, add it to the documentation first.
4. **Real application, sample data only.** Screenshots come from a development database with the sample people from the README; no real names, e-mails or documents.
5. **English** (the application is English).
6. **It works offline** as one self-contained page that can be opened from a file or served from the application: no external fonts, libraries or network calls.

## 4. Technical design (proposal — confirm with the owner)

- **Deliverable:** `docs/interactive-guide/index.html` — a single page with inline CSS and JavaScript. Screenshots are files in `docs/interactive-guide/screenshots/` referenced relatively (or embedded as base64 in a "portable" build).
- **Data-driven:** the content lives in one file, `docs/interactive-guide/guide.json`, and the page only renders it. Roles → flows → steps → hotspots. Updating the guide means editing the JSON and replacing a screenshot, never the HTML.
- **`stale`:** set to `true` when the application changed and the screenshot of the step is outdated or missing. The page then shows a visible notice on that step ("this screen has changed — the picture is being updated") instead of silently showing a wrong picture. A stale step must be covered by an open [screenshot task](tasks/README.md).
- **Hotspot coordinates are percentages** of the screenshot (`x`, `y`, `w`, `h` in 0–100), so the guide works at every window size.

```json
{
  "roles": [
    {
      "id": "requester",
      "title": "Requester",
      "flows": [
        {
          "id": "request-a-card",
          "title": "Request a card",
          "steps": [
            {
              "id": "form-company",
              "screenshot": "screenshots/requester/02-new-request-company.png",
              "title": "Company and accounts",
              "text": "Check the company and choose the main account of the card.",
              "hotspots": [
                { "x": 4, "y": 22, "w": 44, "h": 8, "label": "Company",
                  "description": "Your company, prefilled. Choose another one only if it is wrong.",
                  "goesTo": null },
                { "x": 52, "y": 22, "w": 44, "h": 8, "label": "Main account",
                  "description": "Only card accounts of the company are offered.",
                  "goesTo": null }
              ],
              "stale": false,
              "next": "form-holder"
            }
          ]
        }
      ]
    }
  ]
}
```

- **Look:** the application's own design (primary `#002C5A`, accent `#B06F41`, surface `#F4F6F9`; see [`../../AI/Skills/ui-design-system.md`](../../AI/Skills/ui-design-system.md)), numbered bronze markers on the screenshot, keyboard navigation (arrows), a visible focus state, printable.
- **Role selector** at the top. Because the guide is a static page, it shows the chosen role's guide; once it is integrated into the in-app Help, the roles offered are exactly the audiences of the signed-in person (the same rule as the Markdown help).
- **Authoring workflow:** (1) the owner supplies screenshots; (2) the assistant proposes hotspot rectangles and texts from the screenshot and the help text; (3) the owner reviews in the browser and corrects positions; (4) the flows are committed together with the screenshots.
- **Keeping it current:** a changed screen means a new screenshot and a corrected `guide.json` for the affected steps — part of the documentation upkeep (see [section 7](#7-keeping-it-correct)).

## 5. Screenshot shot list

### How to take them

- **Browser:** a desktop browser at 100 % zoom, window about **1440 px wide**; light theme; the application in English.
- **File:** PNG, the whole page content from the top bar down (scroll captures only where noted). Do not crop the top bar and the left menu — they are part of the context. Keep the same window size for all shots so hotspots line up.
- **Data:** a **fresh database with the sample data** (see "Prepare the data" below). Use the **DEV user switcher** in the top bar (or `ActiveDevUser`) to be the right person; the switcher itself must **not** be visible in the shot — crop it out or capture the page area only, because it does not exist in production.
- **Name and place:** `docs/interactive-guide/screenshots/<role>/<id>-<slug>.png`, using the IDs below, e.g. `requester/R03-form-card-limits.png`. Add a one-line note per shot in the table's "Notes" if anything differs from the description.
- **No real data.** Only the sample people.

### Prepare the data

1. Recreate the database and start the API as described in the [README](../../README.md) (this seeds sample users and three sample requests).
2. Use the sample users: `jana.cista` (fresh requester), `josef.novak` (requester), `pavel.miler` (approver), `alena.asistentova` (assistant), `head.approver` (e-commerce approver), `marta.processor` (processor), `cardex.admin` (administrator).
3. Walk the "Prepare" column of each shot; several shots are successive states of the same request, so take them **in order** while you go through the flow once.

### Requester (as `jana.cista` unless noted)

| ID | Screen / state | How to reach it | Must be visible | Pri |
|----|----------------|-----------------|-----------------|:---:|
| R01 | Start page with **no** cards | Fresh database, before any request | Menu with only two entries; the single **Request a card** button | 1 |
| R02 | New request — A) Company and B) Card holder | **Request a card** | Prefilled data, the **Approver** fields prefilled from the directory (editable) with the hint, the **No approver is needed** tick, red stars | 1 |
| R03 | New request — C) Payment card | Scroll down | Card type, the three limits, **E-commerce** tick, the maximum hint | 1 |
| R04 | New request — D) Attachments | Scroll down | Help text for ID documents, upload zone, a file listed as pending | 1 |
| R05 | Validation message | Set total limit above cash + non-cash, click **Submit for approval** | The red error list | 2 |
| R06 | New request with e-commerce ticked | Tick **E-commerce** | The e-commerce approver field and the hint about the extra approval | 2 |
| R07 | Start page with a tile **Awaiting approver** | After submitting | Orange tile, the "what happens next" sentence, **Open and edit** | 1 |
| R08 | Request detail with the road (4 bubbles) | Open the tile | Bubbles with *Submitted* done and *Approver* current, the sentence below | 1 |
| R09 | Road with the e-commerce phase (5 bubbles) | An e-commerce request waiting for the approver | The extra **E-commerce approval** bubble | 1 |
| R10 | Road after the approver approved | After `pavel.miler` approved | Blue bubbles with names and dates, **Card Office check** current | 1 |
| R11 | Edit form of a submitted request | **Open and edit** on an approved/awaiting request | The info banner that saving restarts the approval; the road on top | 1 |
| R12 | Returned for completion | An approver returns it with a note | **Returned for completion** status, the note shown, the road | 2 |
| R13 | Rejected request | An approver rejects it with a note | Red cross on the road, the note | 2 |
| R14 | Completed card tile (green) and its detail | After the processor completed it | Green tile with the last 4 digits, **Issued card** box, all bubbles done | 1 |
| R15 | History section | Bottom of a request detail | Entries with who / when / what | 2 |
| R16 | **Change / block** form | **Change / block** on the card tile | The action panel (block, new card, password reset), the original-vs-requested table, locked company and card type | 1 |
| R17 | Limit change kind | Change a limit | **Permanent / Temporary** choice with the from–to dates | 2 |
| R18 | Blocked card tile | After a block was completed | Red tile, **Blocked** with the date, **New card after block** | 1 |
| R19 | New card after block form | **New card after block** | The info box about the 10 days, prefilled form | 2 |
| R20 | Menu of a plain requester | Any requester | **My cards & requests**, **New request** only | 1 |
| R21 | New request without an approver | Tick **No approver is needed** in B) Card holder | The approver fields gone, the hint that the requester answers for the declaration | 2 |
| R22 | Tile and road **Waiting for signature** | After the processor marked the bank documents as arrived | Orange tile with the status, **Bank** current, the sentence about signing | 2 |

### Assistant (as `alena.asistentova`)

| ID | Screen / state | How to reach it | Must be visible | Pri |
|----|----------------|-----------------|-----------------|:---:|
| AS01 | New request of an assistant | **New request** | **The card is for** = **Someone else**, empty holder and approver fields, the hint | 1 |
| AS02 | Start page with cards of several people | After filing requests for two or three people | Several tiles with different holder names, top bar **Requester · Assistant** | 1 |
| AS03 | Detail seen by the card holder | As `josef.novak`, a request Alena filed for him | **Filed by** Alena Asistentová in the card holder box | 2 |

### Approver (as `pavel.miler`; R/E for the e-commerce approver as `head.approver`)

| ID | Screen / state | How to reach it | Must be visible | Pri |
|----|----------------|-----------------|-----------------|:---:|
| A01 | Top bar and menu of an approver | Any page while a request waits | **Requester · Approver** in the top bar, **To approve & history** with the number | 1 |
| A02 | **Approvals** page | **To approve & history** | The table **Waiting for your approval** and, below it, **Your decisions** | 1 |
| A03 | Request detail with **Your decision** | Open a waiting request | The road, the decision box, the data to review, the attachments | 1 |
| A04 | Decision with a note | Type a note | **Approve**, **Return for completion**, **Reject** buttons next to the note | 1 |
| A05 | Change request for review | A waiting change request | **Requested change** box and the original → requested table | 2 |
| A06 | E-commerce approver view | As `head.approver`, an e-commerce request after the approver | **Requester · E-commerce approver**, the decision box | 2 |
| A07 | Menu and history after deciding everything | After deciding everything | **To approve & history** stays in the menu without a number; **Your decisions** lists what was decided | 3 |

### Processor (as `marta.processor`)

| ID | Screen / state | How to reach it | Must be visible | Pri |
|----|----------------|-----------------|-----------------|:---:|
| P01 | The register with all lanes | Data with a request in each lane (to process, in approval, issued, blocked, closed) | Legend, lane chips with counts, rows in all colours, the **To process** badge and "waiting" | 1 |
| P02 | Filtered by a chip | Click **To process** | One chip active, **Show all** | 2 |
| P03 | Toolbar: search, filters, **Export** | The register page | Search box, status and type filters, **Export (n)** | 2 |
| P04 | Detail of an Approved request with the processing panel | Open a **To process** row | The road (**Card Office check** current), **Processing (Card Office)** panel with **Send to bank** | 1 |
| P13 | Request sent to the bank | Click **Send to bank** | Status **Sent to bank**, the road with **Bank** current, the panel fields | 1 |
| P14 | Failed mail to the bank | **Send to bank** while the mail service is down | The red message, **Mark as sent by hand** | 3 |
| P05 | Panel filled in | On a **Sent to bank** request enter the last 4 digits and the handover date | **Save** and **Save & mark completed** | 1 |
| P06 | Completed card | After completing | **Issued card** box, green row in the register | 1 |
| P07 | Documents section | Detail of any request | Documents list, **Download**, **Click to add documents** | 2 |
| P08 | Processing a change | An approved change request | The panel without card fields, the **Requested change** box | 1 |
| P09 | Blocked card row | After a completed block | Red row with **Blocked** | 2 |
| P10 | Menu of a processor | Any page | **All cards & requests**, **New request** | 2 |
| P11 | Sent request — **Documents arrived — waiting for signature** | Open a **Sent to bank** new card | The button next to **Save & mark completed**; after the click the status **Waiting for signature** | 1 |
| P12 | Request submitted without an approver | Open such a request in **To process** | The notice in the processing panel, **Approver: None** in the card holder box | 2 |

### Everybody (signing in — no user needed, take it signed out; not in Dev mode)

| ID | Screen / state | How to reach it | Must be visible | Pri |
|----|----------------|-----------------|-----------------|:---:|
| S01 | **Sign in** — e-mail step | Open the application signed out (start the web app with `Auth:Mode` = `EmailCode`) | The card with the e-mail field and **Send me a code**, the explanation | 1 |
| S02 | **Sign in** — code step | After sending a code | The "a 6-digit code is on its way" text, the code field, **Sign in**, the link to start again | 1 |
| S03 | Wrong or expired code | Enter a wrong code | The red message "The code is not valid or has expired" | 3 |
| S04 | Top bar with **Sign out** | Any page when signed in by e-mail code | The **Sign out** button next to the name | 2 |
| S05 | **Sign in** with the Microsoft button | Sign-in page with `Auth:Microsoft:Enabled` on | The **Sign in with Microsoft** button above the e-mail field, the "Otherwise use an e-mail code" line | 2 |

### Administrator (as `cardex.admin`)

| ID | Screen / state | How to reach it | Must be visible | Pri |
|----|----------------|-----------------|-----------------|:---:|
| D01 | Menu with **Administration** | Any page | **Users & roles** and **Allowed domains** entries | 1 |
| D02 | **Users & roles** list | **Users & roles** | Users, roles, status, **Edit**, **you** marker, role descriptions | 1 |
| D03 | Add user form | **+ Add user** | Fields, role select with its hint | 1 |
| D04 | Edit a user — making someone a processor | **Edit** → role **Processor** | Role select, Active tick | 1 |
| D05 | Protection message | Try to demote yourself | The red message | 3 |
| D09 | Edit a user — assistant function | **Edit** → tick **Assistant (requests cards for other people)** | Both functions in **Functions**, the **Assistant** badge in the list | 2 |
| D08 | Edit form of a user bound to Microsoft | **Edit** on a user who signed in with Microsoft | The **Microsoft sign-in** field with **Unlink Microsoft account** | 3 |
| D06 | **Allowed domains** list | **Administration → Allowed domains** | Domains, companies, status, **Edit**, the **How it works** card | 1 |
| D07 | Add domain form | **+ Add domain** | The domain and company fields, the hint, the **Active** tick | 2 |

**Priority:** 1 = needed for the first version, 2 = needed for a complete guide, 3 = nice to have. About **48 screenshots** in total, 29 of them priority 1.

## 6. Acceptance criteria

- Opens from a file with no server and no network.
- Each role sees **only its own** flows; no screenshot or sentence of another role appears.
- Every screenshot has its numbered hotspots with "what it is / what happens on click".
- The process map links each box to the matching step.
- Works with the keyboard and in print; readable on a laptop screen.
- All texts agree with `docs/help/` and `docs/business/` (labels written exactly as on screen).
- `guide.json` references only screenshots that exist, and every flow step is reachable (a test or a script checks this).

## 7. Keeping it correct

The guide is kept current by the documentation skill ([`AI/Skills/documentation-upkeep.md`](../../AI/Skills/documentation-upkeep.md), section 6b), already today, before the guide exists:

1. **The catalogue.** The shot list in section 5 is updated whenever a screen is added, changed or removed.
2. **Screenshot tasks.** When a screenshot must be taken or re-taken because the application changed, the skill creates `tasks/Task-create-new-screenshots-<date>-<slug>.md` (from [`tasks/TEMPLATE.md`](tasks/TEMPLATE.md)) and lists it in [`tasks/README.md`](tasks/README.md), so the team can see **what has to be delivered**. The skill never fakes a screenshot.
3. **`guide.json`** (once it exists): texts are updated from the documentation, affected steps are marked `stale` until the new screenshot is delivered.
4. **Automatic checks** (`DocumentationTests`): task files have valid headers and open tasks are listed; every screenshot referenced by `guide.json` exists; every stale step is covered by an open task.

A later improvement worth considering: **capture the screenshots by script** (a small browser-automation scenario that walks the flows on the sample data) so they can be regenerated after every UI change instead of by hand.

## 8. What to ask the owner first

When the task starts, send this (in the owner's language) **before any build work**:

> I am going to build the interactive guide described in `docs/interactive-guide/PLAN.md`. I need real screenshots first — I must not invent them.
>
> 1. Please prepare a fresh sample database and take the screenshots from section 5 (priority 1 first: R01–R04, R07–R11, R14, R16, R18, R20, A01–A04, P01, P04–P06, P08, D01–D04), as the user named in each table, at about 1440 px width, 100 % zoom, PNG, without the DEV switcher.
> 2. Save them as `docs/interactive-guide/screenshots/<role>/<ID>-<slug>.png` (for example `requester/R03-form-card-limits.png`).
> 3. Tell me which of the screens differ from the description in the table (anything that changed since the plan was written).
> 4. Please confirm the open decisions below.
>
> Open decisions: (a) a standalone page, or also embedded in the in-app Help? (b) English only? (c) should I also build the script that regenerates the screenshots? (d) who reviews the hotspot positions?

Wait for the screenshots (or an explicit "use placeholders") before continuing.

## 9. Open decisions

| # | Question | Default if not decided |
|---|----------|------------------------|
| 1 | Standalone page only, or also shown inside the in-app **Help** section | Standalone first, then embed |
| 2 | Language | English only |
| 3 | Scripted screenshot capture | Not in the first version |
| 4 | Who reviews hotspot positions and texts | The product owner |
| 5 | Where the page is published for users | Decided together with the in-app Help |

## 10. Related

- The in-app **Help** section (a separate planned task) renders [`../help/`](../help/) per role; this guide can later be linked from it.
- Roadmap entry in [`../../AI/Architect.md`](../../AI/Architect.md).
