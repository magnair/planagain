import DOMPurify from 'dompurify';
import { Box } from '@mui/material';

const ALLOWED_TAGS = [
  'p', 'strong', 'em', 's', 'u', 'ul', 'ol', 'li',
  'span', 'a', 'img',
  'table', 'thead', 'tbody', 'tr', 'th', 'td',
  'br', 'h1', 'h2', 'h3', 'h4', 'h5', 'h6',
  'blockquote', 'code', 'pre', 'mark',
];

const ALLOWED_ATTRS = [
  'href', 'src', 'alt', 'style', 'colspan', 'rowspan',
  'target', 'rel', 'class',
];

function sanitize(html: string): string {
  const clean = DOMPurify.sanitize(html, {
    ALLOWED_TAGS,
    ALLOWED_ATTR: ALLOWED_ATTRS,
    FORCE_BODY: true,
    // Hook to enforce rel on links
    RETURN_DOM_FRAGMENT: false,
  });
  // Enforce rel="noopener noreferrer" on all <a> elements
  return clean.replace(/<a\b([^>]*)>/gi, (match, attrs: string) => {
    if (/\brel\s*=/.test(attrs)) {
      return match.replace(/rel\s*=\s*["'][^"']*["']/i, 'rel="noopener noreferrer"');
    }
    return `<a${attrs} rel="noopener noreferrer">`;
  });
}

interface Props {
  content: string;
  className?: string;
}

export default function RichTextViewer({ content, className }: Props) {
  if (!content || content === '<p></p>') return null;

  return (
    <Box
      className={`rte-viewer ${className ?? ''}`}
      dangerouslySetInnerHTML={{ __html: sanitize(content) }}
      sx={{
        '& p': { my: 0.5 },
        '& h1, & h2, & h3': { mt: 1, mb: 0.5 },
        '& ul, & ol': { pl: 3, my: 0.5 },
        '& a': { color: 'primary.main', textDecorationColor: 'primary.main' },
        '& img': { maxWidth: '100%', borderRadius: 1 },
        '& table': { borderCollapse: 'collapse', width: '100%', my: 1 },
        '& th, & td': {
          border: '1px solid',
          borderColor: 'divider',
          px: 1,
          py: 0.5,
          textAlign: 'left',
          verticalAlign: 'top',
        },
        '& th': { bgcolor: 'action.hover', fontWeight: 600 },
        '& blockquote': {
          borderLeft: '3px solid',
          borderColor: 'primary.main',
          pl: 2,
          my: 1,
          color: 'text.secondary',
        },
        '& code': {
          fontFamily: 'monospace',
          bgcolor: 'action.hover',
          px: 0.5,
          borderRadius: 0.5,
          fontSize: '0.875em',
        },
        '& pre': {
          bgcolor: 'action.hover',
          p: 1.5,
          borderRadius: 1,
          overflowX: 'auto',
          '& code': { bgcolor: 'transparent', p: 0 },
        },
        '& mark': { bgcolor: 'transparent' },
      }}
    />
  );
}
