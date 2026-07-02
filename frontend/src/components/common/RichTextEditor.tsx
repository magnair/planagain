import { useState, useRef, useEffect } from 'react';
import { useEditor, EditorContent } from '@tiptap/react';
import StarterKit from '@tiptap/starter-kit';
import { TextStyle } from '@tiptap/extension-text-style';
import { Color } from '@tiptap/extension-color';
import { Highlight } from '@tiptap/extension-highlight';
import { Link } from '@tiptap/extension-link';
import { Image } from '@tiptap/extension-image';
import { Table } from '@tiptap/extension-table';
import { TableRow } from '@tiptap/extension-table-row';
import { TableCell } from '@tiptap/extension-table-cell';
import { TableHeader } from '@tiptap/extension-table-header';
import {
  Box, Divider, IconButton, MenuItem, Select, Tooltip, Typography,
} from '@mui/material';
import FormatBoldIcon from '@mui/icons-material/FormatBold';
import FormatItalicIcon from '@mui/icons-material/FormatItalic';
import FormatStrikethroughIcon from '@mui/icons-material/FormatStrikethrough';
import FormatListBulletedIcon from '@mui/icons-material/FormatListBulleted';
import FormatListNumberedIcon from '@mui/icons-material/FormatListNumbered';
import LinkIcon from '@mui/icons-material/Link';
import LinkOffIcon from '@mui/icons-material/LinkOff';
import ImageIcon from '@mui/icons-material/Image';
import TableChartIcon from '@mui/icons-material/TableChart';
import FormatColorTextIcon from '@mui/icons-material/FormatColorText';
import BorderColorIcon from '@mui/icons-material/BorderColor';
import RemoveIcon from '@mui/icons-material/Remove';
import ViewColumnIcon from '@mui/icons-material/ViewColumn';
import TableRowsIcon from '@mui/icons-material/TableRows';
import ColorPicker from './ColorPicker';
import LinkDialog from './LinkDialog';
import ImageDialog from './ImageDialog';

interface Props {
  content: string;
  onChange: (html: string) => void;
  disabled?: boolean;
  label?: string;
}

const EMPTY_HTML = '<p></p>';

function ToolBtn({
  title, active, onClick, children, disabled,
}: {
  title: string; active?: boolean; onClick: () => void; children: React.ReactNode; disabled?: boolean;
}) {
  return (
    <Tooltip title={title}>
      <span>
        <IconButton
          size="small"
          onClick={onClick}
          disabled={disabled}
          sx={{
            borderRadius: 1,
            p: 0.5,
            color: active ? 'primary.main' : 'action.active',
            bgcolor: active ? 'action.selected' : 'transparent',
            '&:hover': { bgcolor: 'action.hover' },
          }}
        >
          {children}
        </IconButton>
      </span>
    </Tooltip>
  );
}

export default function RichTextEditor({ content, onChange, disabled = false, label }: Props) {
  const [linkDialogOpen, setLinkDialogOpen] = useState(false);
  const [imageDialogOpen, setImageDialogOpen] = useState(false);
  const [linkInitialUrl, setLinkInitialUrl] = useState('');
  const lastEmittedRef = useRef(content);

  const editor = useEditor({
    extensions: [
      StarterKit,
      TextStyle,
      Color,
      Highlight.configure({ multicolor: true }),
      Link.configure({ openOnClick: false, HTMLAttributes: { rel: 'noopener noreferrer' } }),
      Image.configure({ allowBase64: false }),
      Table.configure({ resizable: false }),
      TableRow,
      TableCell,
      TableHeader,
    ],
    content,
    editable: !disabled,
    onUpdate: ({ editor }) => {
      const html = editor.getHTML();
      lastEmittedRef.current = html;
      onChange(html);
    },
  });

  // Sync content when prop changes from outside (e.g., different card opened)
  useEffect(() => {
    if (!editor) return;
    if (content !== lastEmittedRef.current) {
      lastEmittedRef.current = content;
      editor.commands.setContent(content);
    }
  }, [content, editor]);

  // Sync editable state
  useEffect(() => {
    if (editor) editor.setEditable(!disabled);
  }, [disabled, editor]);

  if (!editor) return null;

  const inTable = editor.isActive('table');
  const currentColor = editor.getAttributes('textStyle').color ?? null;
  const currentHighlight = editor.getAttributes('highlight').color ?? null;

  const headingLevel = (): string => {
    if (editor.isActive('heading', { level: 1 })) return '1';
    if (editor.isActive('heading', { level: 2 })) return '2';
    if (editor.isActive('heading', { level: 3 })) return '3';
    return '0';
  };

  const handleLinkOpen = () => {
    const existing = editor.getAttributes('link').href ?? '';
    setLinkInitialUrl(existing);
    setLinkDialogOpen(true);
  };

  const handleLinkConfirm = (url: string, newTab: boolean) => {
    editor.chain().focus().extendMarkRange('link').setLink({
      href: url,
      target: newTab ? '_blank' : null,
    }).run();
  };

  const handleImageConfirm = (src: string, alt: string) => {
    editor.chain().focus().setImage({ src, alt }).run();
  };

  const isEditorEmpty = editor.getHTML() === EMPTY_HTML || editor.isEmpty;

  return (
    <Box>
      {label && (
        <Typography variant="caption" color={disabled ? 'text.disabled' : 'text.secondary'} sx={{ mb: 0.5, display: 'block' }}>
          {label}
        </Typography>
      )}

      <Box
        sx={{
          border: '1px solid',
          borderColor: disabled ? 'action.disabled' : 'rgba(0,0,0,0.23)',
          borderRadius: 1,
          '&:focus-within': disabled ? {} : {
            borderColor: 'primary.main',
            borderWidth: 2,
          },
          opacity: disabled ? 0.6 : 1,
        }}
      >
        {/* Toolbar */}
        {!disabled && (
          <Box
            sx={{
              display: 'flex',
              flexWrap: 'wrap',
              alignItems: 'center',
              gap: 0.25,
              px: 1,
              py: 0.5,
              borderBottom: '1px solid',
              borderColor: 'divider',
              bgcolor: 'action.hover',
              borderRadius: '4px 4px 0 0',
            }}
          >
            {/* Block type */}
            <Select
              value={headingLevel()}
              onChange={e => {
                const v = e.target.value;
                if (v === '0') editor.chain().focus().setParagraph().run();
                else editor.chain().focus().setHeading({ level: Number(v) as 1 | 2 | 3 }).run();
              }}
              size="small"
              variant="standard"
              disableUnderline
              sx={{ fontSize: 13, minWidth: 80, mr: 0.5 }}
            >
              <MenuItem value="0"><Typography variant="body2">Normal</Typography></MenuItem>
              <MenuItem value="1"><Typography variant="h6" component="span" sx={{ fontSize: 14 }}>Heading 1</Typography></MenuItem>
              <MenuItem value="2"><Typography variant="subtitle1" component="span" sx={{ fontSize: 13, fontWeight: 600 }}>Heading 2</Typography></MenuItem>
              <MenuItem value="3"><Typography variant="subtitle2" component="span" sx={{ fontSize: 12 }}>Heading 3</Typography></MenuItem>
            </Select>

            <Divider orientation="vertical" flexItem />

            {/* Text formatting */}
            <ToolBtn title="Bold (Ctrl+B)" active={editor.isActive('bold')} onClick={() => editor.chain().focus().toggleBold().run()}>
              <FormatBoldIcon fontSize="small" />
            </ToolBtn>
            <ToolBtn title="Italic (Ctrl+I)" active={editor.isActive('italic')} onClick={() => editor.chain().focus().toggleItalic().run()}>
              <FormatItalicIcon fontSize="small" />
            </ToolBtn>
            <ToolBtn title="Strikethrough" active={editor.isActive('strike')} onClick={() => editor.chain().focus().toggleStrike().run()}>
              <FormatStrikethroughIcon fontSize="small" />
            </ToolBtn>

            <Divider orientation="vertical" flexItem />

            {/* Color */}
            <ColorPicker
              value={currentColor}
              onChange={c => c ? editor.chain().focus().setColor(c).run() : editor.chain().focus().unsetColor().run()}
              label="Text color"
              icon={<FormatColorTextIcon fontSize="small" />}
              type="text"
            />
            <ColorPicker
              value={currentHighlight}
              onChange={c => c ? editor.chain().focus().setHighlight({ color: c }).run() : editor.chain().focus().unsetHighlight().run()}
              label="Highlight"
              icon={<BorderColorIcon fontSize="small" />}
              type="highlight"
            />

            <Divider orientation="vertical" flexItem />

            {/* Lists */}
            <ToolBtn title="Bullet list" active={editor.isActive('bulletList')} onClick={() => editor.chain().focus().toggleBulletList().run()}>
              <FormatListBulletedIcon fontSize="small" />
            </ToolBtn>
            <ToolBtn title="Ordered list" active={editor.isActive('orderedList')} onClick={() => editor.chain().focus().toggleOrderedList().run()}>
              <FormatListNumberedIcon fontSize="small" />
            </ToolBtn>

            <Divider orientation="vertical" flexItem />

            {/* Link */}
            <ToolBtn title="Insert link" active={editor.isActive('link')} onClick={handleLinkOpen}>
              <LinkIcon fontSize="small" />
            </ToolBtn>
            {editor.isActive('link') && (
              <ToolBtn title="Remove link" onClick={() => editor.chain().focus().unsetLink().run()}>
                <LinkOffIcon fontSize="small" />
              </ToolBtn>
            )}

            {/* Image */}
            <ToolBtn title="Insert image" onClick={() => setImageDialogOpen(true)}>
              <ImageIcon fontSize="small" />
            </ToolBtn>

            <Divider orientation="vertical" flexItem />

            {/* Table */}
            <ToolBtn
              title="Insert table"
              active={inTable}
              onClick={() => {
                if (!inTable) editor.chain().focus().insertTable({ rows: 3, cols: 3, withHeaderRow: true }).run();
              }}
            >
              <TableChartIcon fontSize="small" />
            </ToolBtn>

            {inTable && (
              <>
                <ToolBtn title="Add row below" onClick={() => editor.chain().focus().addRowAfter().run()}>
                  <TableRowsIcon fontSize="small" />
                </ToolBtn>
                <ToolBtn title="Delete row" onClick={() => editor.chain().focus().deleteRow().run()}>
                  <RemoveIcon fontSize="small" />
                </ToolBtn>
                <ToolBtn title="Add column right" onClick={() => editor.chain().focus().addColumnAfter().run()}>
                  <ViewColumnIcon fontSize="small" />
                </ToolBtn>
                <ToolBtn title="Delete column" onClick={() => editor.chain().focus().deleteColumn().run()}>
                  <RemoveIcon fontSize="small" />
                </ToolBtn>
                <ToolBtn title="Delete table" onClick={() => editor.chain().focus().deleteTable().run()}>
                  <TableChartIcon fontSize="small" />
                </ToolBtn>
              </>
            )}
          </Box>
        )}

        {/* Editor content */}
        <Box
          className="rte-editor-wrapper"
          sx={{
            px: 1.5,
            py: 1,
            minHeight: disabled ? 'auto' : 120,
            cursor: disabled ? 'default' : 'text',
            '& .ProseMirror': {
              outline: 'none',
              minHeight: disabled ? 0 : 100,
              '& p.is-editor-empty:first-of-type::before': {
                color: 'text.disabled',
                content: 'attr(data-placeholder)',
                float: 'left',
                height: 0,
                pointerEvents: 'none',
              },
            },
          }}
          onClick={() => !disabled && editor.chain().focus().run()}
        >
          {disabled && isEditorEmpty ? (
            <Typography variant="body2" color="text.disabled" sx={{ py: 0.5 }}>
              No description
            </Typography>
          ) : (
            <EditorContent editor={editor} />
          )}
        </Box>
      </Box>

      <LinkDialog
        open={linkDialogOpen}
        initialUrl={linkInitialUrl}
        onConfirm={handleLinkConfirm}
        onClose={() => setLinkDialogOpen(false)}
      />
      <ImageDialog
        open={imageDialogOpen}
        onConfirm={handleImageConfirm}
        onClose={() => setImageDialogOpen(false)}
      />
    </Box>
  );
}
