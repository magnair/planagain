import { useState } from 'react';
import {
  Box, Button, Checkbox, IconButton, LinearProgress,
  TextField, Typography,
} from '@mui/material';
import AddIcon from '@mui/icons-material/Add';
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined';
import CheckBoxOutlinedIcon from '@mui/icons-material/CheckBoxOutlined';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { checklistApi } from '../../api/checklist';
import type { ChecklistItem } from '../../types';

interface Props {
  cardId: string;
  canEdit: boolean;
  onCountChange?: (total: number, completed: number) => void;
}

export default function ChecklistSection({ cardId, canEdit }: Props) {
  const queryClient = useQueryClient();
  const [newTitle, setNewTitle] = useState('');
  const [adding, setAdding] = useState(false);

  const { data: items = [] } = useQuery({
    queryKey: ['checklist', cardId],
    queryFn: () => checklistApi.list(cardId),
  });

  const invalidate = () => queryClient.invalidateQueries({ queryKey: ['checklist', cardId] });

  const createMutation = useMutation({
    mutationFn: (title: string) => checklistApi.create(cardId, title),
    onSuccess: invalidate,
  });

  const updateMutation = useMutation({
    mutationFn: (item: ChecklistItem) => checklistApi.update(item.id, item.title, item.isCompleted),
    onSuccess: invalidate,
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => checklistApi.delete(id),
    onSuccess: invalidate,
  });

  const handleAdd = async () => {
    if (!newTitle.trim()) return;
    await createMutation.mutateAsync(newTitle.trim());
    setNewTitle('');
    setAdding(false);
  };

  const completed = items.filter(i => i.isCompleted).length;
  const progress = items.length > 0 ? Math.round((completed / items.length) * 100) : 0;

  return (
    <Box>
      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 1 }}>
        <CheckBoxOutlinedIcon fontSize="small" color="action" />
        <Typography variant="subtitle2" sx={{ flex: 1 }}>
          Checklist {items.length > 0 && `(${completed}/${items.length})`}
        </Typography>
      </Box>

      {items.length > 0 && (
        <LinearProgress
          variant="determinate"
          value={progress}
          sx={{ mb: 1, height: 6, borderRadius: 3 }}
          color={progress === 100 ? 'success' : 'primary'}
        />
      )}

      {items.map(item => (
        <Box key={item.id} sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
          <Checkbox
            size="small"
            checked={item.isCompleted}
            disabled={!canEdit}
            onChange={() => updateMutation.mutate({ ...item, isCompleted: !item.isCompleted })}
          />
          <Typography
            variant="body2"
            sx={{ flex: 1, textDecoration: item.isCompleted ? 'line-through' : 'none', color: item.isCompleted ? 'text.secondary' : 'text.primary' }}
          >
            {item.title}
          </Typography>
          {canEdit && (
            <IconButton size="small" onClick={() => deleteMutation.mutate(item.id)} sx={{ opacity: 0.4, '&:hover': { opacity: 1, color: 'error.main' } }}>
              <DeleteOutlinedIcon fontSize="small" />
            </IconButton>
          )}
        </Box>
      ))}

      {canEdit && (
        <Box sx={{ mt: 1 }}>
          {adding ? (
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
              <TextField
                size="small"
                placeholder="Add an item…"
                value={newTitle}
                onChange={e => setNewTitle(e.target.value)}
                autoFocus
                fullWidth
                onKeyDown={e => { if (e.key === 'Enter') handleAdd(); if (e.key === 'Escape') setAdding(false); }}
                slotProps={{ htmlInput: { maxLength: 500 } }}
              />
              <Box sx={{ display: 'flex', gap: 1 }}>
                <Button size="small" variant="contained" onClick={handleAdd} disabled={!newTitle.trim()}>Add</Button>
                <Button size="small" onClick={() => { setAdding(false); setNewTitle(''); }}>Cancel</Button>
              </Box>
            </Box>
          ) : (
            <Button size="small" startIcon={<AddIcon />} onClick={() => setAdding(true)} sx={{ color: 'text.secondary' }}>
              Add item
            </Button>
          )}
        </Box>
      )}
    </Box>
  );
}
