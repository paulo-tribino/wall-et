# cursor-pagination Specification

## Purpose

Return the user, ledger, and ledger membership lists as bounded, ordered pages that clients continue with a cursor.

## Requirements

### Requirement: Bounded list pages
The system SHALL return every list in pages of at most `pageSize` items, using 20 when omitted and accepting 1 through 100. Lists SHALL NOT be addressed by page number.

#### Scenario: Default size
- **WHEN** a client requests a list without a page size
- **THEN** the response contains at most 20 items and reports a page size of 20

#### Scenario: Out-of-range size
- **WHEN** a client requests a page size below 1 or above 100
- **THEN** the system rejects the request as a bad request

### Requirement: Cursor continuation
Each page SHALL report whether more items follow. When they do, its next cursor SHALL be the ID of its last item and SHALL return the items after it; otherwise the next cursor SHALL be null.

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
- **THEN** the next page still starts after that ID

### Requirement: ID order
The system SHALL order every list by item ID, ascending.

#### Scenario: Items span pages
- **WHEN** a list spans several pages
- **THEN** every ID on a page is greater than every ID on the pages before it

### Requirement: Invalid cursors are rejected
The system SHALL reject a cursor that is not a valid ID as a bad request.

#### Scenario: Malformed cursor
- **WHEN** a client sends a cursor that is not a valid ID
- **THEN** the system returns a bad request and no items

### Requirement: Access applies to every page
The system SHALL apply current authentication, membership, and deletion rules to every page request; a cursor SHALL NOT grant access.

#### Scenario: Access lost between pages
- **WHEN** a user's membership ends after they received a cursor
- **THEN** later requests return no data from that ledger
