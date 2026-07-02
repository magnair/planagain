import { useState } from 'react';
import { Box, IconButton, Popover, Tooltip } from '@mui/material';

const PRESET_TEXT_COLORS = [
  '#000000', '#434343', '#666666', '#999999', '#cccccc', '#ffffff',
  '#e60000', '#ff9900', '#ffff00', '#008a00', '#0066cc', '#9933ff',
  '#ff00ff', '#ff4444', '#ffaa44', '#ffff44', '#44bb44', '#4499ff', '#cc44ff',
];

const PRESET_HIGHLIGHT_COLORS = [
  '#ffff00', '#00ff00', '#00ffff', '#ff00ff',
  '#ffaa00', '#ff6666', '#aaffaa', '#aaaaff',
];

interface Props {
  value: string | null;
  onChange: (color: string | null) => void;
  label: string;
  icon: React.ReactNode;
  type?: 'text' | 'highlight';
}

export default function ColorPicker({ value, onChange, label, icon, type = 'text' }: Props) {
  const [anchorEl, setAnchorEl] = useState<HTMLButtonElement | null>(null);
  const presets = type === 'highlight' ? PRESET_HIGHLIGHT_COLORS : PRESET_TEXT_COLORS;

  return (
    <>
      <Tooltip title={label}>
        <IconButton
          size="small"
          onClick={e => setAnchorEl(e.currentTarget)}
          sx={{
            borderRadius: 1,
            position: 'relative',
            '&::after': value ? {
              content: '""',
              position: 'absolute',
              bottom: 2,
              left: 4,
              right: 4,
              height: 3,
              bgcolor: value,
              borderRadius: 1,
            } : {},
          }}
        >
          {icon}
        </IconButton>
      </Tooltip>

      <Popover
        open={Boolean(anchorEl)}
        anchorEl={anchorEl}
        onClose={() => setAnchorEl(null)}
        anchorOrigin={{ vertical: 'bottom', horizontal: 'left' }}
      >
        <Box sx={{ p: 1.5, display: 'flex', flexWrap: 'wrap', gap: 0.5, width: 220 }}>
          <Tooltip title="Remove color">
            <Box
              component="button"
              onClick={() => { onChange(null); setAnchorEl(null); }}
              sx={{
                width: 24, height: 24, border: '1px solid', borderColor: 'divider',
                cursor: 'pointer', borderRadius: 0.5, background: 'none',
                fontSize: 14, display: 'flex', alignItems: 'center', justifyContent: 'center',
                '&:hover': { bgcolor: 'action.hover' },
              }}
            >
              ✕
            </Box>
          </Tooltip>

          {presets.map(c => (
            <Box
              key={c}
              component="button"
              onClick={() => { onChange(c); setAnchorEl(null); }}
              sx={{
                width: 24, height: 24, bgcolor: c, cursor: 'pointer', borderRadius: 0.5,
                border: value === c ? '2px solid' : '1px solid',
                borderColor: value === c ? 'primary.main' : 'divider',
                '&:hover': { opacity: 0.85, transform: 'scale(1.1)' },
                transition: 'all 0.1s',
              }}
            />
          ))}

          <Tooltip title="Custom color">
            <Box
              component="input"
              type="color"
              value={value || '#000000'}
              onChange={e => onChange(e.target.value)}
              sx={{
                width: 24, height: 24, p: 0, border: '1px solid', borderColor: 'divider',
                cursor: 'pointer', borderRadius: 0.5, background: 'none',
              }}
            />
          </Tooltip>
        </Box>
      </Popover>
    </>
  );
}
