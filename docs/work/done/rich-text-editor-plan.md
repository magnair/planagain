# Plan: Rich Text Editor for Card Descriptions

## Goal
Replace the plain textarea for card descriptions with a Tiptap-based WYSIWYG editor supporting rich formatting, images, tables, links, and text color/highlighting.

## Decisions
- Editor library: Tiptap (headless, extensible, active community, good React integration)
- Storage format: HTML string in existing `description` column (no schema change)
- Max length: Increase from 2000 to 20000 characters
- Security: HtmlSanitizer on backend (allowlisted tags), DOMPurify on frontend before render
- Images: URL-only embedding (no file upload to backend)
- Scope: Bold, italic, strikethrough, bullet/ordered lists, headings, links, images, tables, text color, highlight

---

## Phase 1: Backend Changes

**1.1 DTO update (`DTOs/CardDtos.cs`):**
- Change `[MaxLength(2000)]` to `[MaxLength(20000)]` on Description in both `CreateCardRequest` and `UpdateCardRequest`

**1.2 HTML Sanitization (new):**
- Install `HtmlSanitizer` NuGet package
- Create sanitization method in `CardService` (or dedicated helper)
- Allowlisted tags: `p, br, strong, em, s, ul, ol, li, h1-h3, a, img, table, thead, tbody, tr, th, td, span, mark`
- Allowlisted attributes: `href, src, alt, class, style` (style limited to `color`, `background-color`)
- Strip everything else (XSS defense)
- Apply sanitization in `CreateCardAsync` and `UpdateCardAsync` before saving

**1.3 Migration (optional):**
- If PostgreSQL column has explicit length constraint, alter to text (no limit)
- Otherwise no migration needed (EF Core `string?` maps to `text` in PostgreSQL)

---

## Phase 2: Frontend — Tiptap Editor Component

**2.1 Install packages:**
- `@tiptap/react`
- `@tiptap/starter-kit` (bold, italic, strike, lists, headings, code, blockquote)
- `@tiptap/extension-link`
- `@tiptap/extension-image`
- `@tiptap/extension-table` + `@tiptap/extension-table-row` + `@tiptap/extension-table-cell` + `@tiptap/extension-table-header`
- `@tiptap/extension-color` + `@tiptap/extension-text-style`
- `@tiptap/extension-highlight`
- `dompurify` + `@types/dompurify`

**2.2 New component: `src/components/kanban/RichTextEditor.tsx`**
- Props: `content: string`, `onChange: (html: string) => void`, `editable: boolean`
- Uses `useEditor` hook with all extensions
- Renders toolbar (Material UI IconButtons) + editor content area
- Toolbar buttons:
  - Bold, Italic, Strikethrough
  - Bullet list, Ordered list
  - Heading (dropdown: H1, H2, H3)
  - Link (dialog to enter URL)
  - Image (dialog to enter URL + alt text)
  - Table (insert 3x3, add row/column/delete)
  - Text color (color picker popover)
  - Highlight (color picker popover)

**2.3 New component: `src/components/kanban/RichTextViewer.tsx`**
- Read-only Tiptap instance (editable: false) or sanitized `dangerouslySetInnerHTML` with DOMPurify
- Used when `canEdit={false}`

**2.4 Supporting components:**
- `LinkDialog.tsx` — MUI Dialog for entering link URL + text
- `ImageDialog.tsx` — MUI Dialog for entering image URL + alt text
- `ColorPicker.tsx` — Small color palette popover (preset colors grid)

---

## Phase 3: Integration

**3.1 Update `CardDetailDialog.tsx`:**
- Replace `<TextField multiline>` with `<RichTextEditor>` (when editable)
- Replace plain text display with `<RichTextViewer>` (when read-only)
- Pass `card.description` as HTML content
- On save, get HTML from editor via `editor.getHTML()`

**3.2 Frontend XSS defense:**
- Before rendering any HTML from server, pass through DOMPurify
- RichTextViewer always sanitizes before display

**3.3 CSS for editor:**
- Style the editor content area to match MUI theme
- Table borders, image max-width, link colors
- `.ProseMirror` base styles in a dedicated CSS file or styled-component

---

## Phase 4: Testing

**4.1 Backend:**
- Unit test: sanitizer strips malicious HTML (`<script>`, `onerror`, `javascript:` URLs)
- Unit test: allows valid rich content (tables, images, colored text)
- Unit test: respects new max length (20000)

**4.2 Frontend:**
- Component test: RichTextEditor renders toolbar and content
- Component test: bold/italic buttons toggle formatting
- Component test: RichTextViewer sanitizes dangerous HTML before rendering

---

## Files to Create/Modify

### Backend (modify)
- `DTOs/CardDtos.cs` — MaxLength 2000 → 20000
- `Services/CardService.cs` — Add HTML sanitization before save
- `backend.csproj` — Add HtmlSanitizer package

### Frontend (new)
- `src/components/kanban/RichTextEditor.tsx`
- `src/components/kanban/RichTextViewer.tsx`
- `src/components/kanban/LinkDialog.tsx`
- `src/components/kanban/ImageDialog.tsx`
- `src/components/kanban/ColorPicker.tsx`
- `src/components/kanban/editor.css` (ProseMirror styles)

### Frontend (modify)
- `src/components/kanban/CardDetailDialog.tsx` — swap textarea for Tiptap
- `package.json` — add Tiptap + DOMPurify dependencies

---

## Implementation Order

1. **Phase 1** (backend: max length + sanitizer) — no frontend dependency
2. **Phase 2** (frontend: editor component) — parallel with Phase 1
3. **Phase 3** (integration into CardDetailDialog) — depends on 1+2
4. **Phase 4** (testing) — after integration

## Out of Scope
- File upload / image hosting (images are URL-only)
- Collaborative editing (still last-write-wins)
- Markdown import/export
- Code blocks with syntax highlighting
- Mentions (@user)
