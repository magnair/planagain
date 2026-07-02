import { useState } from 'react';
import {
  Box, Button, Chip, Dialog, DialogActions, DialogContent,
  DialogContentText, DialogTitle, Divider, FormControl, IconButton,
  InputLabel, MenuItem, Select, TextField, Typography,
} from '@mui/material';
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined';
import DriveFileMoveOutlinedIcon from '@mui/icons-material/DriveFileMoveOutlined';
import type { Card, CardPriority, Column } from '../../types';
import { cardsApi } from '../../api/cards';
import RichTextEditor from '../common/RichTextEditor';
import RichTextViewer from '../common/RichTextViewer';
import ChecklistSection from './ChecklistSection';
import CardLinksSection from './CardLinksSection';

const priorities: CardPriority[] = ['Low', 'Medium', 'High', 'Critical'];
const priorityColor: Record<CardPriority, 'success' | 'warning' | 'error' | 'secondary'> = {
  Low: 'success', Medium: 'warning', High: 'error', Critical: 'secondary',
};

interface Props {
  card: Card;
  canEdit: boolean;
  columns?: Column[];
  onClose: () => void;
  onUpdated: () => void;
}

export default function CardDetailDialog({ card, canEdit, columns, onClose, onUpdated }: Props) {
  const [title, setTitle] = useState(card.title);
  const [description, setDescription] = useState(card.description ?? '');
  const [priority, setPriority] = useState<CardPriority>(card.priority);
  const [dueDate, setDueDate] = useState(card.dueDate ? card.dueDate.slice(0, 10) : '');
  const [saving, setSaving] = useState(false);
  const [confirmDelete, setConfirmDelete] = useState(false);
  const [moveTarget, setMoveTarget] = useState(card.columnId);

  const handleSave = async () => {
    if (!title.trim()) return;
    setSaving(true);
    try {
      await cardsApi.update(card.id, {
        title: title.trim(),
        description: description || undefined,
        priority,
        dueDate: dueDate || undefined,
      });
      onUpdated();
    } finally {
      setSaving(false);
    }
  };

  const handleDelete = async () => {
    await cardsApi.delete(card.id);
    onUpdated();
  };

  return (
    <Dialog open onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', pb: 1 }}>
        <Typography variant="h6">Card Details</Typography>
        {canEdit && (
          <IconButton onClick={() => setConfirmDelete(true)} color="error" size="small">
            <DeleteOutlinedIcon />
          </IconButton>
        )}
      </DialogTitle>

      <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
        <TextField
          label="Title"
          value={title}
          onChange={e => setTitle(e.target.value)}
          disabled={!canEdit}
          required
          fullWidth
          slotProps={{ htmlInput: { maxLength: 200 } }}
        />

        {canEdit ? (
          <RichTextEditor
            label="Description"
            content={description}
            onChange={setDescription}
          />
        ) : (
          <Box>
            <Typography variant="caption" color="text.secondary" sx={{ mb: 0.5, display: 'block' }}>
              Description
            </Typography>
            <RichTextViewer content={description} />
          </Box>
        )}

        <Box sx={{ display: 'flex', gap: 2 }}>
          <FormControl size="small" sx={{ flex: 1 }}>
            <InputLabel>Priority</InputLabel>
            <Select value={priority} label="Priority" onChange={e => setPriority(e.target.value as CardPriority)} disabled={!canEdit}>
              {priorities.map(p => (
                <MenuItem key={p} value={p}>
                  <Chip label={p} size="small" color={priorityColor[p]} sx={{ mr: 1 }} />{p}
                </MenuItem>
              ))}
            </Select>
          </FormControl>

          <TextField
            label="Due date"
            type="date"
            value={dueDate}
            onChange={e => setDueDate(e.target.value)}
            disabled={!canEdit}
            size="small"
            sx={{ flex: 1 }}
            slotProps={{ inputLabel: { shrink: true } }}
          />
        </Box>

        {card.labels.length > 0 && (
          <Box>
            <Typography variant="caption" color="text.secondary" gutterBottom>Labels</Typography>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 0.5, mt: 0.5 }}>
              {card.labels.map(l => (
                <Chip key={l.id} label={l.name} size="small" sx={{ bgcolor: l.color, color: '#fff' }} />
              ))}
            </Box>
          </Box>
        )}

        {canEdit && columns && columns.length > 1 && (
          <FormControl size="small" fullWidth>
            <InputLabel>Move to column</InputLabel>
            <Select
              value={moveTarget}
              label="Move to column"
              startAdornment={<DriveFileMoveOutlinedIcon sx={{ mr: 1, color: 'action.active' }} fontSize="small" />}
              onChange={async e => {
                const targetColId = e.target.value as string;
                if (targetColId === card.columnId) return;
                setMoveTarget(targetColId);
                await cardsApi.move(card.id, targetColId, 0);
                onUpdated();
              }}
            >
              {columns.map(col => (
                <MenuItem key={col.id} value={col.id} disabled={col.id === card.columnId}>
                  {col.name}{col.id === card.columnId ? ' (current)' : ''}
                </MenuItem>
              ))}
            </Select>
          </FormControl>
        )}

        <Divider />
        <ChecklistSection cardId={card.id} canEdit={canEdit} />

        <Divider />
        <CardLinksSection cardId={card.id} canEdit={canEdit} />

        {canEdit && (
          <Box sx={{ display: 'flex', justifyContent: 'flex-end', gap: 1, mt: 1 }}>
            <Button onClick={onClose}>Cancel</Button>
            <Button variant="contained" onClick={handleSave} disabled={!title.trim() || saving}>
              {saving ? 'Saving…' : 'Save'}
            </Button>
          </Box>
        )}
      </DialogContent>

      <Dialog open={confirmDelete} onClose={() => setConfirmDelete(false)}>
        <DialogTitle>Delete Card</DialogTitle>
        <DialogContent>
          <DialogContentText>
            Are you sure you want to delete "{card.title}"? This action cannot be undone.
          </DialogContentText>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setConfirmDelete(false)}>Cancel</Button>
          <Button onClick={handleDelete} color="error" variant="contained">Delete</Button>
        </DialogActions>
      </Dialog>
    </Dialog>
  );
}
