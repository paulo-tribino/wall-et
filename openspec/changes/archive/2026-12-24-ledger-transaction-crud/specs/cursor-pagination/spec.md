# Spec Delta

## MODIFIED Requirements

### Requirement: Cursor continuation
Each page SHALL report whether more items follow. When they do, its next cursor SHALL be the ID of its last item and SHALL return the items after it in the list's order; otherwise the next cursor SHALL be null.

#### Scenario: Traverse an unchanged list
- **WHEN** a client follows the cursors until none is returned
- **THEN** every visible item is returned exactly once

#### Scenario: Exactly full last page
- **WHEN** the remaining item count equals the page size
- **THEN** the page reports no further items and a null cursor

#### Scenario: Empty list
- **WHEN** a client requests a list with no visible items
- **THEN** the system returns no items, no further items, and a null cursor

#### Scenario: Cursor item removed
- **WHEN** the item named by a cursor is deleted before the next request
- **THEN** the next page still starts after that item's position

### Requirement: ID order
The system SHALL order every list by item ID, ascending, except the ledger transaction list.

#### Scenario: Items span pages
- **WHEN** a list ordered by ID spans several pages
- **THEN** every ID on a page is greater than every ID on the pages before it

### Requirement: Invalid cursors are rejected
The system SHALL reject a cursor that is not a valid ID as a bad request. The ledger transaction list SHALL also reject an ID that never belonged to a transaction of that ledger, with the same response whether or not the transaction exists elsewhere.

#### Scenario: Malformed cursor
- **WHEN** a client sends a cursor that is not a valid ID
- **THEN** the system returns a bad request and no items

#### Scenario: Cursor from another ledger
- **WHEN** a client sends the ledger transaction list the ID of an unknown transaction or of one from another ledger
- **THEN** the system returns the same bad request in each case and no items

## ADDED Requirements

### Requirement: Ledger transaction order
The system SHALL order the ledger transaction list by transaction date and time, newest first, and by transaction ID, descending, when dates are equal.

#### Scenario: Backdated transaction
- **WHEN** a transaction dated last week is recorded after one dated today
- **THEN** today's transaction appears first

#### Scenario: Equal dates across pages
- **WHEN** transactions with the same date and time span two pages
- **THEN** following the cursor returns each of them exactly once

#### Scenario: Date edited during traversal
- **WHEN** the date of a transaction other than the cursor changes while a client is following cursors
- **THEN** that transaction can be skipped or repeated, and all unchanged transactions are still returned exactly once

#### Scenario: Cursor transaction's date edited
- **WHEN** the date of the transaction named by the cursor changes before the next request
- **THEN** the next page starts from its new position, so other transactions can be skipped or repeated
