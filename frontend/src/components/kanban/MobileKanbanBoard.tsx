import { useState } from 'react';
import {
  Box, Button, Chip, Fab, IconButton, Paper, Tab, Tabs,
  TextField, Typography,
} from '@mui/material';
import AddIcon from '@mui/icons-material/Add';
import CloseIcon from '@mui/icons-material/Close';
import type { Card, Column } from '../../types';
import KanbanCard from './KanbanCard';
import CardDetailDialog from './CardDetailDialog';
import CreateColumnDialog from './CreateColumnDialog';
import { cardsApi } from '../../api/cards';

interface Props {
  boardId: string;
  columns: Column[];
  cards: Record<string, Card[]>;
  canEdit: boolean;
  onColumnsChange: (cols: Column[]) => void;
  onCardsChange: (cards: Record<string, Card[]>) => void;
  onRefresh: () => void;
}

export default function MobileKanbanBoard({ boardId, columns, cards, canEdit, onColumnsChange, onRefresh }: Props) {
  const [activeTab, setActiveTab] = useState(0);
  const [selectedCard, setSelectedCard] = useState<Card | null>(null);
  const [addingCard, setAddingCard] = useState(false);
  const [newCardTitle, setNewCardTitle] = useState('');
  const [addColumnOpen, setAddColumnOpen] = useState(false);

  const currentColumn = columns[activeTab];
  const currentCards = currentColumn ? (cards[currentColumn.id] ?? []) : [];

  const addCard = async () => {
    if (!newCardTitle.trim() || !currentColumn) return;
    await cardsApi.create(currentColumn.id, { title: newCardTitle.trim(), priority: 'Medium' });
    setNewCardTitle('');
    setAddingCard(false);
    onRefresh();
  };

  return (
    <Box sx={{ display: 'flex', flexDirection: 'column', height: '100%' }}>
      {/* Column tabs */}
      <Box sx={{ borderBottom: 1, borderColor: 'divider', bgcolor: 'background.paper' }}>
        <Tabs
          value={activeTab}
          onChange={(_, v) => setActiveTab(v)}
          variant="scrollable"
          scrollButtons="auto"
          sx={{ minHeight: 42 }}
        >
          {columns.map(col => (
            <Tab
              key={col.id}
              label={
                <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                  <span>{col.name}</span>
                  <Chip label={(cards[col.id] ?? []).length} size="small" sx={{ height: 18, fontSize: 11 }} />
                </Box>
              }
              sx={{ minHeight: 42, textTransform: 'none', py: 0 }}
            />
          ))}
          {canEdit && (
            <Tab
              icon={<AddIcon fontSize="small" />}
              onClick={e => { e.stopPropagation(); setAddColumnOpen(true); }}
              sx={{ minHeight: 42, minWidth: 48 }}
            />
          )}
        </Tabs>
      </Box>

      {/* Cards list */}
      <Box sx={{ flex: 1, overflow: 'auto', p: 2 }}>
        {currentCards.map(card => (
          <KanbanCard key={card.id} card={card} onClick={() => setSelectedCard(card)} />
        ))}

        {currentCards.length === 0 && (
          <Typography color="text.secondary" sx={{ textAlign: 'center', mt: 4 }}>
            No cards in this column
          </Typography>
        )}

        {/* Inline add card */}
        {addingCard && (
          <Paper sx={{ p: 1.5, mt: 1 }}>
            <TextField
              size="small"
              placeholder="Card title…"
              value={newCardTitle}
              onChange={e => setNewCardTitle(e.target.value)}
              autoFocus
              fullWidth
              onKeyDown={e => { if (e.key === 'Enter') { e.preventDefault(); addCard(); } if (e.key === 'Escape') setAddingCard(false); }}
              slotProps={{ htmlInput: { maxLength: 200 } }}
            />
            <Box sx={{ display: 'flex', gap: 1, mt: 1 }}>
              <Button size="small" variant="contained" onClick={addCard} disabled={!newCardTitle.trim()}>Add</Button>
              <IconButton size="small" onClick={() => setAddingCard(false)}><CloseIcon fontSize="small" /></IconButton>
            </Box>
          </Paper>
        )}
      </Box>

      {/* FAB to add card */}
      {canEdit && !addingCard && (
        <Fab
          color="primary"
          size="medium"
          onClick={() => setAddingCard(true)}
          sx={{ position: 'absolute', bottom: 16, right: 16 }}
        >
          <AddIcon />
        </Fab>
      )}

      {/* Card detail dialog with columns for Move to */}
      {selectedCard && (
        <CardDetailDialog
          card={selectedCard}
          canEdit={canEdit}
          columns={columns}
          onClose={() => setSelectedCard(null)}
          onUpdated={() => { setSelectedCard(null); onRefresh(); }}
        />
      )}

      <CreateColumnDialog
        open={addColumnOpen}
        onClose={() => setAddColumnOpen(false)}
        onCreated={col => {
          setAddColumnOpen(false);
          onColumnsChange([...columns, col]);
          onRefresh();
        }}
        boardId={boardId}
      />
    </Box>
  );
}
