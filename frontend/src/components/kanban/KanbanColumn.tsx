import { useState } from 'react';
import { Box, Button, IconButton, Paper, Typography, TextField } from '@mui/material';
import AddIcon from '@mui/icons-material/Add';
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined';
import DragIndicatorIcon from '@mui/icons-material/DragIndicator';
import CheckIcon from '@mui/icons-material/Check';
import CloseIcon from '@mui/icons-material/Close';
import { useSortable, SortableContext, verticalListSortingStrategy } from '@dnd-kit/sortable';
import { CSS } from '@dnd-kit/utilities';
import type { Card, Column } from '../../types';
import KanbanCard from './KanbanCard';
import CardDetailDialog from './CardDetailDialog';
import { columnsApi } from '../../api/columns';
import { cardsApi } from '../../api/cards';

interface Props {
  column: Column;
  columns: Column[];
  cards: Card[];
  canEdit: boolean;
  onUpdated: () => void;
}

export default function KanbanColumn({ column, columns, cards, canEdit, onUpdated }: Props) {
  const [editingName, setEditingName] = useState(false);
  const [nameValue, setNameValue] = useState(column.name);
  const [selectedCard, setSelectedCard] = useState<Card | null>(null);
  const [addingCard, setAddingCard] = useState(false);
  const [newCardTitle, setNewCardTitle] = useState('');

  const { attributes, listeners, setNodeRef, transform, transition, isDragging } = useSortable({
    id: column.id,
    data: { type: 'Column', column },
  });

  const style = {
    transform: CSS.Transform.toString(transform),
    transition,
    opacity: isDragging ? 0.4 : 1,
  };

  const saveName = async () => {
    if (nameValue.trim() && nameValue.trim() !== column.name) {
      await columnsApi.update(column.id, nameValue.trim());
      onUpdated();
    }
    setEditingName(false);
  };

  const deleteColumn = async () => {
    if (!window.confirm(`Delete column "${column.name}" and all its cards?`)) return;
    await columnsApi.delete(column.id);
    onUpdated();
  };

  const addCard = async () => {
    if (!newCardTitle.trim()) return;
    await cardsApi.create(column.id, { title: newCardTitle.trim(), priority: 'Medium' });
    setNewCardTitle('');
    setAddingCard(false);
    onUpdated();
  };

  return (
    <>
      <Paper
        ref={setNodeRef}
        style={style}
        elevation={0}
        sx={{
          width: 272,
          flexShrink: 0,
          bgcolor: '#EBECF0',
          borderRadius: 2,
          display: 'flex',
          flexDirection: 'column',
          maxHeight: '100%',
        }}
      >
        {/* Column header */}
        <Box sx={{ display: 'flex', alignItems: 'center', px: 1.5, pt: 1.5, pb: 1, gap: 0.5 }}>
          {canEdit && (
            <Box {...attributes} {...listeners} sx={{ cursor: 'grab', display: 'flex', color: 'action.disabled', '&:hover': { color: 'text.secondary' } }}>
              <DragIndicatorIcon fontSize="small" />
            </Box>
          )}

          {editingName ? (
            <>
              <TextField
                value={nameValue}
                onChange={e => setNameValue(e.target.value)}
                size="small"
                autoFocus
                onKeyDown={e => { if (e.key === 'Enter') saveName(); if (e.key === 'Escape') { setNameValue(column.name); setEditingName(false); } }}
                sx={{ flex: 1 }}
                slotProps={{ htmlInput: { maxLength: 100 } }}
              />
              <IconButton size="small" onClick={saveName}><CheckIcon fontSize="small" /></IconButton>
              <IconButton size="small" onClick={() => { setNameValue(column.name); setEditingName(false); }}><CloseIcon fontSize="small" /></IconButton>
            </>
          ) : (
            <>
              <Typography
                variant="subtitle2"
                sx={{ flex: 1, fontWeight: 700, cursor: canEdit ? 'pointer' : 'default' }}
                onClick={() => canEdit && setEditingName(true)}
              >
                {column.name}
              </Typography>
              <Typography variant="caption" color="text.secondary" sx={{ px: 0.5 }}>{cards.length}</Typography>
              {canEdit && (
                <IconButton size="small" onClick={deleteColumn} sx={{ color: 'action.disabled', '&:hover': { color: 'error.main' } }}>
                  <DeleteOutlinedIcon fontSize="small" />
                </IconButton>
              )}
            </>
          )}
        </Box>

        {/* Cards */}
        <Box sx={{ px: 1, pb: 1, overflowY: 'auto', flex: 1 }}>
          <SortableContext items={cards.map(c => c.id)} strategy={verticalListSortingStrategy}>
            {cards.map(card => (
              <KanbanCard key={card.id} card={card} onClick={() => setSelectedCard(card)} />
            ))}
          </SortableContext>
        </Box>

        {/* Add card */}
        {canEdit && (
          <Box sx={{ px: 1, pb: 1 }}>
            {addingCard ? (
              <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
                <TextField
                  size="small"
                  placeholder="Card title…"
                  value={newCardTitle}
                  onChange={e => setNewCardTitle(e.target.value)}
                  autoFocus
                  multiline
                  onKeyDown={e => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); addCard(); } if (e.key === 'Escape') setAddingCard(false); }}
                  slotProps={{ htmlInput: { maxLength: 200 } }}
                  sx={{ bgcolor: 'background.paper', borderRadius: 1 }}
                />
                <Box sx={{ display: 'flex', gap: 1 }}>
                  <Button size="small" variant="contained" onClick={addCard} disabled={!newCardTitle.trim()}>Add</Button>
                  <IconButton size="small" onClick={() => setAddingCard(false)}><CloseIcon fontSize="small" /></IconButton>
                </Box>
              </Box>
            ) : (
              <Button size="small" startIcon={<AddIcon />} fullWidth onClick={() => setAddingCard(true)}
                sx={{ justifyContent: 'flex-start', color: 'text.secondary', '&:hover': { bgcolor: 'rgba(0,0,0,0.06)' } }}>
                Add a card
              </Button>
            )}
          </Box>
        )}
      </Paper>

      {selectedCard && (
        <CardDetailDialog
          card={selectedCard}
          canEdit={canEdit}
          columns={columns}
          onClose={() => setSelectedCard(null)}
          onUpdated={() => { setSelectedCard(null); onUpdated(); }}
        />
      )}
    </>
  );
}
