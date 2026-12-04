# 0001 – Requirement interpretations
Status: Accepted

- **Approver may perform Owner steps (T2–T5)** on any CAR. Source: roles table ("Approver: everything an Owner can") and US-03 ("not the assigned owner and not an Approver").
- **Only the creating Initiator opens a Draft (T1).** Source: T1 "Initiator (creator)".
- **Reassigning the owner** is allowed for an Approver on any CAR that is not Closed or Cancelled (FR-03 "open CAR"). A Draft reassignment sends no email.
- **Overdue** = due date before plant-local today and status not Closed/Cancelled (FR-31). Draft CARs with a due date therefore count.
- **Due-soon** is sent once per CAR when the due date is within the next 3 days (not exactly on day 3), so a missed day (app stopped) still catches up.
- **Notification dedup key** = event + CAR + channel + recipient + (history entry id for events, date for overdue). A second rejection is a new logical event.
- **Owner/approver validation**: the owner must hold Car.Owner or higher; the approver must hold Car.Approver (FR table, section 2).
- **Seed CSV columns** are assumed (see README); `car-seed.csv` was not in the supplied files.
- **Token storage**: the JWT is kept in memory only, so reloading the page signs the user out.
