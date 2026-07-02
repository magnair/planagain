import { Box, Chip, Paper, Typography, Avatar, AvatarGroup, Tooltip } from '@mui/material';
import AccessTimeIcon from '@mui/icons-material/AccessTime';
import CheckBoxOutlinedIcon from '@mui/icons-material/CheckBoxOutlined';
import LinkIcon from '@mui/icons-material/Link';
import { useSortable } from '@dnd-kit/sortable';
import { CSS } from '@dnd-kit/utilities';
import type { Card, CardPriority } from '../../types';

const priorityColor: Record<CardPriority, string> = {
  Low: '#22c55e',
  Medium: '#f59e0b',
  High: '#ef4444',
  Critical: '#7c3aed',
};

interface Props { card: Card; onClick?: () => void; isOverlay?: boolean }

export default function KanbanCard({ card, onClick, isOverlay }: Props) {
  const { setNodeRef, attributes, listeners, transform, transition, isDragging } = useSortable({
    id: card.id,
    data: { type: 'Card', card },
  });

  const style = {
    transform: CSS.Transform.toString(transform),
    transition,
  };

  const isOverdue = card.dueDate && new Date(card.dueDate) < new Date() && !isOverlay;

  return (
    <Paper
      ref={setNodeRef}
      style={style}
      {...attributes}
      {...listeners}
      onClick={onClick}
      elevation={isOverlay ? 4 : 1}
      sx={{
        p: 1.5,
        mb: 1,
        cursor: isOverlay ? 'grabbing' : 'pointer',
        opacity: isDragging ? 0 : 1,
        borderLeft: `4px solid ${priorityColor[card.priority]}`,
        bgcolor: 'background.paper',
        borderRadius: '6px',
        '&:hover': { boxShadow: 3 },
        userSelect: 'none',
      }}
    >
      {card.labels.length > 0 && (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 0.5, mb: 1 }}>
          {card.labels.map(l => (
            <Box key={l.id} sx={{ width: 40, height: 8, borderRadius: 1, bgcolor: l.color }} title={l.name} />
          ))}
        </Box>
      )}

      <Typography variant="body2" sx={{ fontWeight: 500, lineHeight: 1.4 }}>{card.title}</Typography>

      <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', mt: 1, flexWrap: 'wrap', gap: 0.5 }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
          {card.dueDate && (
            <Chip
              icon={<AccessTimeIcon />}
              label={new Date(card.dueDate).toLocaleDateString()}
              size="small"
              color={isOverdue ? 'error' : 'default'}
              variant="outlined"
              sx={{ height: 20, fontSize: 11 }}
            />
          )}
          {card.checklistTotal > 0 && (
            <Chip
              icon={<CheckBoxOutlinedIcon />}
              label={`${card.checklistCompleted}/${card.checklistTotal}`}
              size="small"
              color={card.checklistCompleted === card.checklistTotal ? 'success' : 'default'}
              variant="outlined"
              sx={{ height: 20, fontSize: 11 }}
            />
          )}
          {card.linksCount > 0 && (
            <Chip
              icon={<LinkIcon />}
              label={card.linksCount}
              size="small"
              variant="outlined"
              sx={{ height: 20, fontSize: 11 }}
            />
          )}
        </Box>

        {card.assignees.length > 0 && (
          <AvatarGroup max={3} sx={{ '& .MuiAvatar-root': { width: 22, height: 22, fontSize: 11 } }}>
            {card.assignees.map(a => (
              <Tooltip key={a.id} title={a.name}>
                <Avatar src={a.avatarUrl} alt={a.name}>{a.name[0]}</Avatar>
              </Tooltip>
            ))}
          </AvatarGroup>
        )}
      </Box>
    </Paper>
  );
}
