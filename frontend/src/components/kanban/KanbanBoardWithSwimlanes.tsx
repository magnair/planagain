import { useState } from 'react';
import { Box, Button, IconButton, Paper, TextField, Typography } from '@mui/material';
import AddIcon from '@mui/icons-material/Add';
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined';
import DragIndicatorIcon from '@mui/icons-material/DragIndicator';
import CheckIcon from '@mui/icons-material/Check';
import CloseIcon from '@mui/icons-material/Close';
import {
  DndContext, DragOverlay,
  PointerSensor, useSensor, useSensors,
  closestCorners,
  type DragEndEvent, type DragStartEvent,
} from '@dnd-kit/core';
import {
  SortableContext, arrayMove, horizontalListSortingStrategy, verticalListSortingStrategy,
  useSortable,
} from '@dnd-kit/sortable';
import { CSS } from '@dnd-kit/utilities';
import type { Card, Column, Swimlane } from '../../types';
import KanbanCard from './KanbanCard';
import SwimlaneRow from './SwimlaneRow';
import SwimlaneCell from './SwimlaneCell';
import CreateColumnDialog from './CreateColumnDialog';
import { swimlanesApi } from '../../api/swimlanes';
import { columnsApi } from '../../api/columns';
import { cardsApi } from '../../api/cards';

interface ColumnHeaderProps {
  column: Column;
  canEdit: boolean;
  onUpdated: () => void;
}

function ColumnHeader({ column, canEdit, onUpdated }: ColumnHeaderProps) {
  const [editing, setEditing] = useState(false);
  const [name, setName] = useState(column.name);
  const { attributes, listeners, setNodeRef, transform, transition, isDragging } = useSortable({
    id: column.id,
    data: { type: 'Column', column },
  });

  const save = async () => {
    if (name.trim() && name.trim() !== column.name) {
      await columnsApi.update(column.id, name.trim());
      onUpdated();
    }
    setEditing(false);
  };

  const del = async () => {
    if (!window.confirm(`Delete column "${column.name}" and all its cards?`)) return;
    await columnsApi.delete(column.id);
    onUpdated();
  };

  return (
    <Box
      ref={setNodeRef}
      style={{ transform: CSS.Transform.toString(transform), transition, opacity: isDragging ? 0.4 : 1 }}
      sx={{ width: 272, flexShrink: 0, px: 1.5, py: 1, borderRight: '1px solid', borderColor: 'divider', display: 'flex', alignItems: 'center', gap: 0.5, bgcolor: 'background.paper' }}
    >
      {canEdit && (
        <Box {...attributes} {...listeners} sx={{ cursor: 'grab', color: 'action.disabled', display: 'flex', '&:hover': { color: 'text.secondary' } }}>
          <DragIndicatorIcon fontSize="small" />
        </Box>
      )}
      {editing ? (
        <>
          <TextField value={name} onChange={e => setName(e.target.value)} size="small" autoFocus sx={{ flex: 1 }}
            onKeyDown={e => { if (e.key === 'Enter') save(); if (e.key === 'Escape') { setName(column.name); setEditing(false); } }}
            slotProps={{ htmlInput: { maxLength: 100 } }} />
          <IconButton size="small" onClick={save}><CheckIcon fontSize="small" /></IconButton>
          <IconButton size="small" onClick={() => { setName(column.name); setEditing(false); }}><CloseIcon fontSize="small" /></IconButton>
        </>
      ) : (
        <>
          <Typography variant="subtitle2" sx={{ flex: 1, fontWeight: 700, cursor: canEdit ? 'pointer' : 'default' }} onClick={() => canEdit && setEditing(true)}>
            {column.name}
          </Typography>
          {canEdit && (
            <IconButton size="small" onClick={del} sx={{ color: 'action.disabled', '&:hover': { color: 'error.main' } }}>
              <DeleteOutlinedIcon fontSize="small" />
            </IconButton>
          )}
        </>
      )}
    </Box>
  );
}

interface Props {
  boardId: string;
  columns: Column[];
  swimlanes: Swimlane[];
  cards: Record<string, Card[]>;
  canEdit: boolean;
  onSwimlanesChange: (swimlanes: Swimlane[]) => void;
  onColumnsChange: (columns: Column[]) => void;
  onRefresh: () => void;
}

export default function KanbanBoardWithSwimlanes({
  boardId, columns, swimlanes, cards, canEdit, onSwimlanesChange, onColumnsChange, onRefresh,
}: Props) {
  const [activeCard, setActiveCard] = useState<Card | null>(null);
  const [addingSwimlaneName, setAddingSwimlaneName] = useState('');
  const [addingSwimlane, setAddingSwimlane] = useState(false);
  const [addColumnOpen, setAddColumnOpen] = useState(false);

  const sensors = useSensors(useSensor(PointerSensor, { activationConstraint: { distance: 8 } }));

  const getCardsForSwimlane = (swimlaneId: string): Record<string, Card[]> => {
    const result: Record<string, Card[]> = {};
    for (const col of columns) {
      result[col.id] = (cards[col.id] ?? []).filter(c => c.swimlaneId === swimlaneId);
    }
    return result;
  };

  const getUnassignedCards = (): Record<string, Card[]> => {
    const result: Record<string, Card[]> = {};
    for (const col of columns) {
      result[col.id] = (cards[col.id] ?? []).filter(c => !c.swimlaneId);
    }
    return result;
  };

  const handleDragStart = ({ active }: DragStartEvent) => {
    if (active.data.current?.type === 'Card') setActiveCard(active.data.current.card);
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

    if (active.data.current?.type === 'Swimlane') {
      const oldIdx = swimlanes.findIndex(s => s.id === active.id);
      const newIdx = swimlanes.findIndex(s => s.id === over.id);
      if (oldIdx === newIdx) return;
      const reordered = arrayMove(swimlanes, oldIdx, newIdx).map((s, i) => ({ ...s, order: i }));
      onSwimlanesChange(reordered);
      await swimlanesApi.reorder(boardId, reordered.map(s => s.id));
      return;
    }

    if (active.data.current?.type === 'Card') {
      const card = active.data.current.card as Card;
      const overData = over.data.current;
      let targetColumnId = card.columnId;
      let targetSwimlaneId: string | undefined = card.swimlaneId;

      if (overData?.type === 'Card') {
        targetColumnId = overData.card.columnId;
        targetSwimlaneId = overData.card.swimlaneId;
      } else if (overData?.type === 'Cell') {
        targetColumnId = overData.columnId;
        targetSwimlaneId = overData.swimlaneId;
      }

      await cardsApi.move(card.id, targetColumnId, 0, targetSwimlaneId);
      onRefresh();
    }
  };

  const addSwimlane = async () => {
    if (!addingSwimlaneName.trim()) return;
    await swimlanesApi.create(boardId, addingSwimlaneName.trim());
    setAddingSwimlaneName('');
    setAddingSwimlane(false);
    onRefresh();
  };

  const unassigned = getUnassignedCards();
  const hasSwimlanes = swimlanes.length > 0;

  return (
    <DndContext sensors={sensors} collisionDetection={closestCorners} onDragStart={handleDragStart} onDragEnd={handleDragEnd}>
      <Box sx={{ overflowX: 'auto', overflowY: 'auto', height: '100%', bgcolor: '#F4F5F7' }}>

        {/* Sticky column header row */}
        <Box sx={{ display: 'flex', position: 'sticky', top: 0, zIndex: 10, borderBottom: '2px solid', borderColor: 'divider' }}>
          {/* Swimlane gutter placeholder */}
          {hasSwimlanes && <Box sx={{ width: 8, flexShrink: 0, bgcolor: 'background.paper', borderRight: '1px solid', borderColor: 'divider' }} />}
          <SortableContext items={columns.map(c => c.id)} strategy={horizontalListSortingStrategy}>
            {columns.map(col => (
              <ColumnHeader key={col.id} column={col} canEdit={canEdit} onUpdated={onRefresh} />
            ))}
          </SortableContext>
          {canEdit && (
            <Box sx={{ flexShrink: 0, display: 'flex', alignItems: 'center', px: 1, bgcolor: 'background.paper' }}>
              <Button size="small" startIcon={<AddIcon />} onClick={() => setAddColumnOpen(true)} sx={{ whiteSpace: 'nowrap', borderStyle: 'dashed' }} variant="outlined">
                Add column
              </Button>
            </Box>
          )}
        </Box>

        {/* Unassigned / default row — always visible */}
        <Box sx={{ borderBottom: hasSwimlanes ? '2px solid' : 'none', borderColor: 'divider' }}>
          {hasSwimlanes && (
            <Box sx={{ display: 'flex', alignItems: 'center', bgcolor: '#EBECF0', borderBottom: '1px solid', borderColor: 'divider', px: 1, py: 0.5 }}>
              {/* gutter */}
              <Box sx={{ width: 8, flexShrink: 0 }} />
              <Typography variant="caption" color="text.secondary" sx={{ fontStyle: 'italic' }}>No swimlane</Typography>
            </Box>
          )}
          <Box sx={{ display: 'flex' }}>
            {hasSwimlanes && <Box sx={{ width: 8, flexShrink: 0, bgcolor: '#EBECF0', borderRight: '1px solid', borderColor: 'divider' }} />}
            {columns.map(col => (
              <Box key={col.id} sx={{ width: 272, flexShrink: 0 }}>
                <SwimlaneCell
                  columnId={col.id}
                  cards={unassigned[col.id] ?? []}
                  canEdit={canEdit}
                  columns={columns}
                  onRefresh={onRefresh}
                />
              </Box>
            ))}
          </Box>
        </Box>

        {/* Named swimlane rows */}
        <SortableContext items={swimlanes.map(s => s.id)} strategy={verticalListSortingStrategy}>
          {swimlanes.map(swimlane => (
            <SwimlaneRow
              key={swimlane.id}
              swimlane={swimlane}
              columns={columns}
              cards={getCardsForSwimlane(swimlane.id)}
              canEdit={canEdit}
              onRefresh={onRefresh}
            />
          ))}
        </SortableContext>

        {/* Add swimlane */}
        {canEdit && (
          <Box sx={{ p: 2 }}>
            {addingSwimlane ? (
              <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                <Paper variant="outlined" sx={{ flex: 1, maxWidth: 300 }}>
                  <TextField
                    size="small"
                    placeholder="Swimlane name…"
                    value={addingSwimlaneName}
                    onChange={e => setAddingSwimlaneName(e.target.value)}
                    onKeyDown={e => { if (e.key === 'Enter') addSwimlane(); if (e.key === 'Escape') setAddingSwimlane(false); }}
                    autoFocus
                    fullWidth
                    slotProps={{ htmlInput: { maxLength: 100 } }}
                  />
                </Paper>
                <Button size="small" variant="contained" onClick={addSwimlane} disabled={!addingSwimlaneName.trim()}>Add</Button>
                <Button size="small" onClick={() => { setAddingSwimlane(false); setAddingSwimlaneName(''); }}>Cancel</Button>
              </Box>
            ) : (
              <Button startIcon={<AddIcon />} variant="outlined" size="small" onClick={() => setAddingSwimlane(true)} sx={{ borderStyle: 'dashed' }}>
                Add swimlane
              </Button>
            )}
          </Box>
        )}
      </Box>

      <DragOverlay>
        {activeCard && <KanbanCard card={activeCard} isOverlay />}
      </DragOverlay>

      <CreateColumnDialog
        open={addColumnOpen}
        onClose={() => setAddColumnOpen(false)}
        onCreated={col => { setAddColumnOpen(false); onColumnsChange([...columns, col]); onRefresh(); }}
        boardId={boardId}
      />
    </DndContext>
  );
}
