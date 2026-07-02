import { useState } from 'react';
import {
  Box, Collapse, IconButton, TextField, Tooltip, Typography,
} from '@mui/material';
import ExpandMoreIcon from '@mui/icons-material/ExpandMore';
import ExpandLessIcon from '@mui/icons-material/ExpandLess';
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined';
import CheckIcon from '@mui/icons-material/Check';
import CloseIcon from '@mui/icons-material/Close';
import DragIndicatorIcon from '@mui/icons-material/DragIndicator';
import { useSortable } from '@dnd-kit/sortable';
import { CSS } from '@dnd-kit/utilities';
import type { Card, Column, Swimlane } from '../../types';
import SwimlaneCell from './SwimlaneCell';
import { swimlanesApi } from '../../api/swimlanes';

interface Props {
  swimlane: Swimlane;
  columns: Column[];
  cards: Record<string, Card[]>; // keyed by columnId, pre-filtered for this swimlane
  canEdit: boolean;
  onRefresh: () => void;
}

export default function SwimlaneRow({ swimlane, columns, cards, canEdit, onRefresh }: Props) {
  const [collapsed, setCollapsed] = useState(false);
  const [editing, setEditing] = useState(false);
  const [nameValue, setNameValue] = useState(swimlane.name);

  const { attributes, listeners, setNodeRef, transform, transition, isDragging } = useSortable({
    id: swimlane.id,
    data: { type: 'Swimlane', swimlane },
  });

  const style = {
    transform: CSS.Transform.toString(transform),
    transition,
    opacity: isDragging ? 0.4 : 1,
  };

  const saveName = async () => {
    if (nameValue.trim() && nameValue.trim() !== swimlane.name) {
      await swimlanesApi.update(swimlane.id, nameValue.trim());
      onRefresh();
    }
    setEditing(false);
  };

  const deleteSwimlane = async () => {
    if (!window.confirm(`Delete swimlane "${swimlane.name}" and unassign all its cards?`)) return;
    await swimlanesApi.delete(swimlane.id);
    onRefresh();
  };

  return (
    <Box ref={setNodeRef} style={style} sx={{ borderBottom: '2px solid', borderColor: 'divider' }}>
      {/* Swimlane header */}
      <Box sx={{ display: 'flex', alignItems: 'center', bgcolor: '#EBECF0', borderBottom: '1px solid', borderColor: 'divider', px: 1, py: 0.5, minWidth: 0 }}>
        <IconButton size="small" onClick={() => setCollapsed(c => !c)} sx={{ mr: 0.5 }}>
          {collapsed ? <ExpandMoreIcon fontSize="small" /> : <ExpandLessIcon fontSize="small" />}
        </IconButton>

        {canEdit && (
          <Box {...attributes} {...listeners} sx={{ cursor: 'grab', display: 'flex', color: 'action.disabled', mr: 0.5 }}>
            <DragIndicatorIcon fontSize="small" />
          </Box>
        )}

        {editing ? (
          <>
            <TextField
              value={nameValue}
              onChange={e => setNameValue(e.target.value)}
              size="small"
              autoFocus
              onKeyDown={e => { if (e.key === 'Enter') saveName(); if (e.key === 'Escape') { setNameValue(swimlane.name); setEditing(false); } }}
              sx={{ flex: 1 }}
              slotProps={{ htmlInput: { maxLength: 100 } }}
            />
            <IconButton size="small" onClick={saveName}><CheckIcon fontSize="small" /></IconButton>
            <IconButton size="small" onClick={() => { setNameValue(swimlane.name); setEditing(false); }}><CloseIcon fontSize="small" /></IconButton>
          </>
        ) : (
          <>
            <Typography
              variant="subtitle2"
              sx={{ flex: 1, fontWeight: 700, cursor: canEdit ? 'pointer' : 'default' }}
              onClick={() => canEdit && setEditing(true)}
            >
              {swimlane.name}
            </Typography>
            {canEdit && (
              <Tooltip title="Delete swimlane">
                <IconButton size="small" onClick={deleteSwimlane} sx={{ color: 'action.disabled', '&:hover': { color: 'error.main' } }}>
                  <DeleteOutlinedIcon fontSize="small" />
                </IconButton>
              </Tooltip>
            )}
          </>
        )}
      </Box>

      {/* Cells row */}
      <Collapse in={!collapsed}>
        <Box sx={{ display: 'flex' }}>
          {columns.map(col => (
            <Box key={col.id} sx={{ width: 272, flexShrink: 0 }}>
              <SwimlaneCell
                columnId={col.id}
                swimlaneId={swimlane.id}
                cards={cards[col.id] ?? []}
                canEdit={canEdit}
                columns={columns}
                onRefresh={onRefresh}
              />
            </Box>
          ))}
        </Box>
      </Collapse>
    </Box>
  );
}
