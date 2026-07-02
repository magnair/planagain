import { useState } from 'react';
import { Box, Button } from '@mui/material';
import AddIcon from '@mui/icons-material/Add';
import {
  DndContext, DragOverlay,
  PointerSensor, useSensor, useSensors,
  closestCorners,
  type DragEndEvent, type DragOverEvent, type DragStartEvent,
} from '@dnd-kit/core';
import {
  SortableContext, arrayMove, horizontalListSortingStrategy,
} from '@dnd-kit/sortable';
import type { Card, Column } from '../../types';
import KanbanColumn from './KanbanColumn';
import KanbanCard from './KanbanCard';
import CreateColumnDialog from './CreateColumnDialog';
import { columnsApi } from '../../api/columns';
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

export default function KanbanBoard({ boardId, columns, cards, canEdit, onColumnsChange, onCardsChange, onRefresh }: Props) {
  const [addColumnOpen, setAddColumnOpen] = useState(false);
  const [activeCard, setActiveCard] = useState<Card | null>(null);

  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 8 } }),
  );

  const handleDragStart = ({ active }: DragStartEvent) => {
    if (active.data.current?.type === 'Card') setActiveCard(active.data.current.card);
  };

  const handleDragOver = ({ active, over }: DragOverEvent) => {
    if (!over || active.data.current?.type !== 'Card') return;
    const activeColId = active.data.current.card.columnId as string;
    const overColId = (over.data.current?.type === 'Card'
      ? over.data.current.card.columnId
      : over.id) as string;

    if (activeColId === overColId) return;

    const newCards = { ...cards };
    const sourceCards = [...(newCards[activeColId] ?? [])];
    const destCards = [...(newCards[overColId] ?? [])];
    const cardIdx = sourceCards.findIndex(c => c.id === active.id);
    if (cardIdx === -1) return;

    const [moved] = sourceCards.splice(cardIdx, 1);
    moved.columnId = overColId;
    destCards.push(moved);
    newCards[activeColId] = sourceCards;
    newCards[overColId] = destCards;
    onCardsChange(newCards);
  };

  const handleDragEnd = async ({ active, over }: DragEndEvent) => {
    setActiveCard(null);
    if (!over) return;

    if (active.data.current?.type === 'Column') {
      const oldIdx = columns.findIndex(c => c.id === active.id);
      const newIdx = columns.findIndex(c => c.id === over.id);
      if (oldIdx === newIdx) return;
      const reordered = arrayMove(columns, oldIdx, newIdx).map((c, i) => ({ ...c, order: i }));
      onColumnsChange(reordered);
      await columnsApi.reorder(boardId, reordered.map(c => c.id));
      return;
    }

    if (active.data.current?.type === 'Card') {
      const card = active.data.current.card as Card;
      const targetColId = (over.data.current?.type === 'Card'
        ? over.data.current.card.columnId
        : over.id) as string;
      const targetCards = cards[targetColId] ?? [];
      const targetIdx = over.data.current?.type === 'Card'
        ? targetCards.findIndex(c => c.id === over.id)
        : targetCards.length;

      await cardsApi.move(card.id, targetColId, targetIdx < 0 ? 0 : targetIdx);
      onRefresh();
    }
  };

  return (
    <DndContext sensors={sensors} collisionDetection={closestCorners} onDragStart={handleDragStart} onDragOver={handleDragOver} onDragEnd={handleDragEnd}>
      <Box
        sx={{
          display: 'flex',
          gap: 2,
          p: 3,
          height: '100%',
          overflowX: 'auto',
          overflowY: 'hidden',
          alignItems: 'flex-start',
          bgcolor: '#F4F5F7',
        }}
      >
        <SortableContext items={columns.map(c => c.id)} strategy={horizontalListSortingStrategy}>
          {columns.map(col => (
            <KanbanColumn
              key={col.id}
              column={col}
              columns={columns}
              cards={cards[col.id] ?? []}
              canEdit={canEdit}
              onUpdated={onRefresh}
            />
          ))}
        </SortableContext>

        {canEdit && (
          <Box sx={{ flexShrink: 0 }}>
            <Button
              variant="outlined"
              startIcon={<AddIcon />}
              onClick={() => setAddColumnOpen(true)}
              sx={{ width: 272, height: 40, borderStyle: 'dashed' }}
            >
              Add column
            </Button>
          </Box>
        )}
      </Box>

      <DragOverlay>
        {activeCard && <KanbanCard card={activeCard} isOverlay />}
      </DragOverlay>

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
    </DndContext>
  );
}
