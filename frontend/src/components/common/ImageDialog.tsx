import { useState, useEffect } from 'react';
import {
  Button, Dialog, DialogActions, DialogContent, DialogTitle, TextField,
} from '@mui/material';

interface Props {
  open: boolean;
  onConfirm: (src: string, alt: string) => void;
  onClose: () => void;
}

export default function ImageDialog({ open, onConfirm, onClose }: Props) {
  const [src, setSrc] = useState('');
  const [alt, setAlt] = useState('');

  useEffect(() => {
    if (open) {
      setSrc('');
      setAlt('');
    }
  }, [open]);

  const handleConfirm = () => {
    const trimmed = src.trim();
    if (!trimmed) return;
    onConfirm(trimmed, alt.trim());
    onClose();
  };

  return (
    <Dialog open={open} onClose={onClose} maxWidth="xs" fullWidth>
      <DialogTitle>Insert Image</DialogTitle>
      <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: '12px !important' }}>
        <TextField
          autoFocus
          fullWidth
          size="small"
          label="Image URL"
          value={src}
          onChange={e => setSrc(e.target.value)}
          onKeyDown={e => e.key === 'Enter' && handleConfirm()}
          placeholder="https://example.com/image.png"
        />
        <TextField
          fullWidth
          size="small"
          label="Alt text"
          value={alt}
          onChange={e => setAlt(e.target.value)}
          placeholder="Describe the image"
        />
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button onClick={handleConfirm} variant="contained" disabled={!src.trim()}>
          Insert
        </Button>
      </DialogActions>
    </Dialog>
  );
}
