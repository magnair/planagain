import { useState } from 'react';
import {
  Button, Dialog, DialogActions, DialogContent,
  DialogTitle, TextField,
} from '@mui/material';
import { boardsApi } from '../../api/boards';

interface Props { open: boolean; onClose: () => void; onCreated: () => void }

export default function CreateBoardDialog({ open, onClose, onCreated }: Props) {
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [saving, setSaving] = useState(false);

  const handleSubmit = async () => {
    if (!name.trim()) return;
    setSaving(true);
    try {
      await boardsApi.create({ name: name.trim(), description: description.trim() || undefined });
      setName(''); setDescription('');
      onCreated();
    } finally {
      setSaving(false);
    }
  };

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>New Board</DialogTitle>
      <DialogContent sx={{ pt: '16px !important', display: 'flex', flexDirection: 'column', gap: 2 }}>
        <TextField
          label="Board name"
          value={name}
          onChange={e => setName(e.target.value)}
          autoFocus
          required
          slotProps={{ htmlInput: { maxLength: 100 } }}
          onKeyDown={e => e.key === 'Enter' && handleSubmit()}
        />
        <TextField
          label="Description (optional)"
          value={description}
          onChange={e => setDescription(e.target.value)}
          multiline
          rows={2}
          slotProps={{ htmlInput: { maxLength: 500 } }}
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
