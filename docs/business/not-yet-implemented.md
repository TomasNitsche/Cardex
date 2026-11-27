---
title: What is not implemented yet
audience: business
reviewed: 2026-11-26
---

# What is not implemented yet

The business input (the specification workbook) describes more than the application does today. This list is kept honest: what is **missing or only simulated**. When something is built, it moves from here into the process documents.

| Area | Today | Wanted |
|------|-------|--------|
| **Sign-in with the company Microsoft account** | Built and tested, but **switched off**: it needs the application to be registered with Microsoft by IT. Until then people sign in with an e-mail code (see [sign-in.md](sign-in.md)); in the development environment a user switcher replaces sign-in | The registration, then the switch on; employees and supervisors of the largest companies loaded from the company directory (a source still has to be provided) |
| **Company directory** (supervisor proposed as the approver, e-commerce approver, holder data) | Simulated with a few sample people | The company's HR directory of users |
| **Companies and bank accounts** | Simulated codebooks | The company codebook (club registry); the rule for when only card accounts or all accounts are offered will be supplied |
| **Mail** | Sign-in codes and notifications are sent through the company mail service when it is configured; without it (development) mails are only written to the application log. The mail to the bank (sent when Card Office clicks **Send to bank**) cannot be sent for real yet: the mail service cannot carry attachments. When a mail fails the request keeps its status and the **History** shows *Sending to bank failed* / *Notification failed* — nothing is retried; Card Office sends the request to the bank themselves and clicks **Mark as sent by hand** | Real mail with the request and attachments to the bank, Card Office in copy |
| **Documents to the requester** (*Přístup…*, *Dokument ke kartě…*) and the **attachment to the framework agreement** for Card Office | Not produced | Generated or attached and sent according to the schema |
| **Report** | The processor exports what the grid shows (filtered) to an Excel file (.xlsx) | Reports defined later from the application data |
| **Temporary limits** | Recorded in the history of the card; the card's limits are not switched automatically on the dates | To be decided |
| **Urgent block** | A block goes through the full approval route | To be decided whether a block may skip approvals |
| **Who needs no approver** | The requester ticks **No approver is needed** and answers for it; Card Office checks the declaration when processing. The application does not verify it | To be clarified how the application could recognise such people (e.g. board members) |
| **Bank paperwork and signatures** | The bank sends its documents on paper; Card Office records **Waiting for signature** by hand and stores the signed documents on the request | Kept manual until the bank offers something else |
| **Kinds of documents** | Documents are files without a kind (e.g. *salary-deduction agreement*, *amendment*); everybody who may open the request sees all of its documents, including those added by Card Office | Possibly a document kind and documents visible only to Card Office |
| **Processor notification** | The processor learns of an approved request from the grid (**To process**) and the copy of the bank mail | An explicit notification |
| **Retention of attachments** (ID scans) | Not defined | Rules with the data-protection owner |
| **Production database and hosting** | Local development database | To be defined |
