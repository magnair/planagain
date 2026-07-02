# Plan: Board Layout Redesign — Swimlanes, Card Indicators, Visual Polish

## Goal
Redesign the Kanban board to match the Kanban Tool reference (kanbantool.com style). Add swimlanes, card checklists, link attachments, card indicators on tiles, "+" add-card buttons per cell, and priority color strips.

## Decisions
- Swimlanes: User-defined named groups (CRUD by owner/editors)
- Boards without swimlanes: flat column view (backward compatible)
- Card colors: Priority-based colored left border strip (Trello style)
- Card indicators on tiles: due date badge, checklist progress, link icon, assignee avatars, priority strip
- Add checklists/subtasks feature
- Link attachments (URL only, no file upload)
- "+" buttons in each swimlane/column cell

---

## Phase 1: Data Model — Swimlanes & Checklists

### Backend

**1.1 New Models:**
- `Swimlane { Id, BoardId, Name, Order }` — same pattern as Column
- `ChecklistItem { Id, CardId, Title, IsCompleted, Order }`
- `CardLink { Id, CardId, Url, Title? }`

**1.2 DbContext updates:**
- Add `DbSet<Swimlane>`, `DbSet<ChecklistItem>`, `DbSet<CardLink>`
- Configure keys, FK relationships, cascade deletes

**1.3 Card model change:**
- Add `SwimlaneId?` (nullable Guid) to `Card` — nullable for backward compatibility (no swimlane = flat view)

**1.4 EF Migration:**
- Add Swimlanes table
- Add ChecklistItems table
- Add CardLinks table
- Add Card.SwimlaneId FK (nullable)

**1.5 New DTOs:**
- `SwimlaneDto(Id, BoardId, Name, Order)`
- `CreateSwimlaneRequest(Name)`
- `UpdateSwimlaneRequest(Name)`
- `ReorderSwimlanesRequest(List<Guid> SwimlaneIds)`
- `ChecklistItemDto(Id, Title, IsCompleted, Order)`
- `CreateChecklistItemRequest(Title)`
- `UpdateChecklistItemRequest(Title, IsCompleted)`
- `CardLinkDto(Id, Url, Title?)`
- `CreateCardLinkRequest(Url, Title?)`

**1.6 New Services:**
- `ISwimlaneService` / `SwimlaneService` — CRUD + reorder (same pattern as ColumnService)
- `IChecklistService` / `ChecklistService` — CRUD for checklist items on a card
- `ICardLinkService` / `CardLinkService` — CRUD for links on a card

**1.7 New Controllers:**
- `SwimlanesController` — `GET/POST /api/boards/{boardId}/swimlanes`, `PUT/DELETE /api/swimlanes/{id}`, `PUT reorder`
- `ChecklistController` — `GET/POST /api/cards/{cardId}/checklist`, `PUT/DELETE /api/checklist/{id}`
- `CardLinksController` — `GET/POST /api/cards/{cardId}/links`, `DELETE /api/links/{id}`

**1.8 Update CardService:**
- Include checklist items count + completed count in CardDto
- Include links count in CardDto
- Support `SwimlaneId` in create/move operations

**1.9 SignalR events:**
- `SwimlaneCreated`, `SwimlaneUpdated`, `SwimlaneDeleted`, `SwimlanesReordered`
- `ChecklistUpdated` (when item toggled/added/removed)
- `CardLinksUpdated`

---

## Phase 2: Frontend — Types & API

**2.1 Type updates (`types/index.ts`):**
- Swimlane: { id, boardId, name, order }
- ChecklistItem: { id, title, isCompleted, order }
- CardLink: { id, url, title? }
- Card: { ...existing, swimlaneId?, checklistTotal, checklistCompleted, linksCount }

**2.2 New API modules:**
- `api/swimlanes.ts` — CRUD + reorder
- `api/checklist.ts` — CRUD for checklist items
- `api/cardLinks.ts` — CRUD for card links

**2.3 Update `api/cards.ts`:**
- Add swimlaneId to create/move requests

---

## Phase 3: Frontend — Swimlane Board Layout

**3.1 New `KanbanBoardWithSwimlanes` component:**
- Layout: horizontal scroll container
- Renders as a grid/table:
  - Header row: column names (same as current)
  - Each swimlane row: swimlane name on left, then cells for each column
  - Each cell: cards filtered by (columnId + swimlaneId), with "+" button

**3.2 Board rendering logic (BoardPage):**
- If board has swimlanes → render `KanbanBoardWithSwimlanes`
- If board has no swimlanes → render existing `KanbanBoard` (flat view)
- Add "Add Swimlane" button (visible to editors/owners)

**3.3 Swimlane row component:**
- Collapsible (click to expand/collapse)
- Left gutter: swimlane name (editable inline), drag handle for reorder, delete button
- Each cell: cards list + "+" quick-add button

**3.4 Drag-and-drop updates:**
- Cards can be dragged between cells (changing both column AND swimlane)
- Swimlane rows can be reordered vertically (drag handle)
- Column drag stays the same (header row)

**3.5 "+" Add card buttons:**
- In each cell (column/swimlane intersection)
- Click → inline title input (same pattern as current column footer)
- Auto-assigns both columnId and swimlaneId

---

## Phase 4: Frontend — Card Tile Redesign

**4.1 Updated `KanbanCard` component:**
```
┌─ Paper (border-left 4px = priority color)
├─ Labels row (small colored pills, if any)
├─ Title (body2, medium weight)
└─ Footer row (flex, gap 1)
   ├─ Due date chip (calendar icon + date, red if overdue)
   ├─ Checklist badge (checkbox icon + "2/5", if checklist exists)
   ├─ Link icon (chain icon + count, if links exist)
   └─ Assignees (AvatarGroup, pushed to right)
```

**4.2 Priority color mapping:**
- Low: green (#22c55e)
- Medium: amber (#f59e0b)
- High: red (#ef4444)
- Critical: purple (#7c3aed)

**4.3 Card indicators:**
- Due date: `CalendarToday` icon + formatted date, chip turns red/bold if overdue
- Checklist: `CheckBox` icon + "completed/total" text
- Links: `Link` icon + count badge
- Compact and icon-based (no full text, just icons + numbers)

---

## Phase 5: Frontend — CardDetailDialog Enhancements

**5.1 Checklist section:**
- Render below description
- List of items with checkboxes (toggle on click)
- "Add item" inline input
- Drag-to-reorder items
- Delete item (X button)
- Progress bar at top of section

**5.2 Links section:**
- Render below checklist
- List of links (URL displayed, clickable, opens in new tab)
- "Add link" button → input for URL + optional title
- Delete link (X button)

**5.3 Swimlane selector:**
- If board has swimlanes, show "Swimlane" dropdown in dialog
- Allows moving card to different swimlane

---

## Phase 6: Visual Polish & Styling

**6.1 Board background:**
- Light gray background (#f4f5f7) matching Kanban Tool
- Column backgrounds: slightly lighter (#ebecf0)

**6.2 Card styling:**
- White card background
- Subtle shadow (elevation 1)
- Rounded corners (8px)
- Hover: slight elevation increase
- Priority strip: 4px solid left border

**6.3 Swimlane styling:**
- Row separator lines between swimlanes
- Swimlane name in left gutter (bold, rotated or fixed-width column)
- Alternating subtle row backgrounds (optional)
- Collapse/expand arrow

**6.4 Compact density:**
- Cards should be compact (padding 8-12px)
- Column width: 272px (current, keep)
- Minimum cell height when empty

---

## Phase 7: Testing

**7.1 Backend unit tests:**
- SwimlaneService: CRUD, reorder, access control
- ChecklistService: CRUD, toggle, ordering
- CardLinkService: CRUD
- CardService updated: swimlaneId on create/move, checklist/link counts

**7.2 Backend integration tests:**
- Swimlane lifecycle via HTTP
- Checklist lifecycle via HTTP
- Card creation with swimlaneId

**7.3 Frontend component tests:**
- KanbanBoardWithSwimlanes renders grid correctly
- KanbanCard shows indicators (due date, checklist, links)
- Checklist section toggles items
- "+" button creates card in correct cell

---

## Files to Create/Modify

### Backend (new)
- `Models/Swimlane.cs`
- `Models/ChecklistItem.cs`
- `Models/CardLink.cs`
- `DTOs/SwimlaneDtos.cs`
- `DTOs/ChecklistDtos.cs`
- `DTOs/CardLinkDtos.cs`
- `Services/ISwimlaneService.cs` + `SwimlaneService.cs`
- `Services/IChecklistService.cs` + `ChecklistService.cs`
- `Services/ICardLinkService.cs` + `CardLinkService.cs`
- `Controllers/SwimlanesController.cs`
- `Controllers/ChecklistController.cs`
- `Controllers/CardLinksController.cs`
- `Migrations/AddSwimlanesAndChecklists.cs`

### Backend (modify)
- `Models/Card.cs` — add SwimlaneId?
- `Data/KanbanDbContext.cs` — add DbSets + config
- `DTOs/CardDtos.cs` — add checklistTotal, checklistCompleted, linksCount, swimlaneId
- `Services/CardService.cs` — include counts, handle swimlaneId
- `Program.cs` — register new services

### Frontend (new)
- `src/api/swimlanes.ts`
- `src/api/checklist.ts`
- `src/api/cardLinks.ts`
- `src/components/kanban/KanbanBoardWithSwimlanes.tsx`
- `src/components/kanban/SwimlaneRow.tsx`
- `src/components/kanban/SwimlaneCell.tsx`
- `src/components/kanban/ChecklistSection.tsx`
- `src/components/kanban/CardLinksSection.tsx`

### Frontend (modify)
- `src/types/index.ts` — Swimlane, ChecklistItem, CardLink, Card updates
- `src/components/kanban/KanbanCard.tsx` — indicators redesign
- `src/components/kanban/CardDetailDialog.tsx` — checklist + links sections
- `src/pages/BoardPage.tsx` — swimlane query + conditional rendering
- `src/hooks/useSignalR.ts` — new event handlers

---

## Implementation Order (dependencies)

1. **Phase 1** (backend models + migration) — everything depends on this
2. **Phase 2** (frontend types + API) — depends on Phase 1
3. **Phase 4** (card tile redesign) — parallel with Phase 3, no swimlane dependency
4. **Phase 3** (swimlane layout) — depends on Phase 1+2
5. **Phase 5** (dialog enhancements) — depends on Phase 1+2
6. **Phase 6** (visual polish) — after 3+4+5 are functional
7. **Phase 7** (testing) — throughout, but full suite at end

## Out of Scope
- Card cover images
- Swimlane WIP limits
- Column WIP limits
- Card aging visualization
- Time tracking
- Card templates
