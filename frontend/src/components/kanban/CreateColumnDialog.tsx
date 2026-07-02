import { useState } from 'react';
import {
  Button, Dialog, DialogActions, DialogContent, DialogTitle, TextField,
} from '@mui/material';
import { columnsApi } from '../../api/columns';
import type { Column } from '../../types';

interface Props { open: boolean; onClose: () => void; onCreated: (col: Column) => void; boardId: string }

export default function CreateColumnDialog({ open, onClose, onCreated, boardId }: Props) {
  const [name, setName] = useState('');
  const [saving, setSaving] = useState(false);

  const handleSubmit = async () => {
    if (!name.trim()) return;
    setSaving(true);
    try {
      const col = await columnsApi.create(boardId, name.trim());
      setName('');
      onCreated(col);
    } finally {
      setSaving(false);
    }
  };

  return (
    <Dialog open={open} onClose={onClose} maxWidth="xs" fullWidth>
      <DialogTitle>New Column</DialogTitle>
      <DialogContent sx={{ pt: '16px !important' }}>
        <TextField
          label="Column name"
          value={name}
          onChange={e => setName(e.target.value)}
          autoFocus
          fullWidth
          slotProps={{ htmlInput: { maxLength: 100 } }}
          onKeyDown={e => e.key === 'Enter' && handleSubmit()}
        />
      </DialogContent>
      <DialogActions sx={{ px: 3, pb: 2 }}>
        <Button onClick={onClose}>Cancel</Button>
        <Button variant="contained" onClick={handleSubmit} disabled={!name.trim() || saving}>
          {saving ? 'Creating…' : 'Create'}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
