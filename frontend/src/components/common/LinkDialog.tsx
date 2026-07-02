import { useState } from 'react';
import {
  Button, Checkbox, Dialog, DialogActions, DialogContent,
  DialogTitle, FormControlLabel, TextField,
} from '@mui/material';

interface Props {
  open: boolean;
  initialUrl?: string;
  onConfirm: (url: string, newTab: boolean) => void;
  onClose: () => void;
}

export default function LinkDialog({ open, initialUrl = '', onConfirm, onClose }: Props) {
  const [url, setUrl] = useState(initialUrl);
  const [newTab, setNewTab] = useState(true);
  const [wasOpen, setWasOpen] = useState(false);

  // Reset the form when the dialog opens, syncing to the latest initialUrl.
  if (open && !wasOpen) {
    setWasOpen(true);
    setUrl(initialUrl);
    setNewTab(true);
  } else if (!open && wasOpen) {
    setWasOpen(false);
  }

  const handleConfirm = () => {
    const trimmed = url.trim();
    if (!trimmed) return;
    onConfirm(trimmed, newTab);
    onClose();
  };

  return (
    <Dialog open={open} onClose={onClose} maxWidth="xs" fullWidth>
      <DialogTitle>Insert Link</DialogTitle>
      <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, pt: '12px !important' }}>
        <TextField
          autoFocus
          fullWidth
          size="small"
          label="URL"
          value={url}
          onChange={e => setUrl(e.target.value)}
          onKeyDown={e => e.key === 'Enter' && handleConfirm()}
          placeholder="https://example.com"
        />
        <FormControlLabel
          control={<Checkbox size="small" checked={newTab} onChange={e => setNewTab(e.target.checked)} />}
          label="Open in new tab"
        />
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button onClick={handleConfirm} variant="contained" disabled={!url.trim()}>
          Insert
        </Button>
      </DialogActions>
    </Dialog>
  );
}
