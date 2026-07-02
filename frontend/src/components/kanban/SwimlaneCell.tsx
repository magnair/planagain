import { useState } from 'react';
import { Box, Button, IconButton, TextField } from '@mui/material';
import AddIcon from '@mui/icons-material/Add';
import CloseIcon from '@mui/icons-material/Close';
import {
  SortableContext,
  verticalListSortingStrategy,
} from '@dnd-kit/sortable';
import { useDroppable } from '@dnd-kit/core';
import type { Card } from '../../types';
import KanbanCard from './KanbanCard';
import CardDetailDialog from './CardDetailDialog';
import { cardsApi } from '../../api/cards';
import type { Column } from '../../types';

interface Props {
  columnId: string;
  swimlaneId?: string;
  cards: Card[];
  canEdit: boolean;
  columns: Column[];
  onRefresh: () => void;
}

const cellId = (colId: string, slId: string) => `cell-${colId}-${slId}`;

export default function SwimlaneCell({ columnId, swimlaneId, cards, canEdit, columns, onRefresh }: Props) {
  const [selectedCard, setSelectedCard] = useState<Card | null>(null);
  const [addingCard, setAddingCard] = useState(false);
  const [newCardTitle, setNewCardTitle] = useState('');

  const droppableId = cellId(columnId, swimlaneId ?? 'unassigned');
  const { setNodeRef } = useDroppable({ id: droppableId, data: { type: 'Cell', columnId, swimlaneId } });

  const addCard = async () => {
    if (!newCardTitle.trim()) return;
    await cardsApi.create(columnId, { title: newCardTitle.trim(), priority: 'Medium', swimlaneId });
    setNewCardTitle('');
    setAddingCard(false);
    onRefresh();
  };
  return (
    <>
      <Box
        ref={setNodeRef}
        sx={{
          minHeight: 80,
          px: 1,
          py: 0.5,
          bgcolor: '#F4F5F7',
          borderRight: '1px solid',
          borderColor: 'divider',
        }}
      >
        <SortableContext items={cards.map(c => c.id)} strategy={verticalListSortingStrategy}>
          {cards.map(card => (
            <KanbanCard key={card.id} card={card} onClick={() => setSelectedCard(card)} />
          ))}
        </SortableContext>

        {canEdit && (
          <Box>
            {addingCard ? (
              <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1, mt: 0.5 }}>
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
              <Button
                size="small"
                startIcon={<AddIcon />}
                fullWidth
                onClick={() => setAddingCard(true)}
                sx={{ justifyContent: 'flex-start', color: 'text.disabled', fontSize: 12, '&:hover': { color: 'text.secondary', bgcolor: 'rgba(0,0,0,0.04)' } }}
              >
                Add card
              </Button>
            )}
          </Box>
        )}
      </Box>

      {selectedCard && (
        <CardDetailDialog
          card={selectedCard}
          canEdit={canEdit}
          columns={columns}
          onClose={() => setSelectedCard(null)}
          onUpdated={() => { setSelectedCard(null); onRefresh(); }}
        />
      )}
    </>
  );
}
