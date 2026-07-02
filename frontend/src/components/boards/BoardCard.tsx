import { Card, CardActionArea, CardContent, Chip, Typography, Box } from '@mui/material';
import GroupIcon from '@mui/icons-material/Group';
import type { Board } from '../../types';

const roleColor: Record<string, 'default' | 'primary' | 'secondary'> = {
  Owner: 'primary',
  Editor: 'secondary',
  Viewer: 'default',
};

interface Props { board: Board; onClick: () => void }

export default function BoardCard({ board, onClick }: Props) {
  return (
    <Card sx={{ height: '100%' }}>
      <CardActionArea onClick={onClick} sx={{ height: '100%' }}>
        <CardContent>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', mb: 1 }}>
            <Typography variant="h6" noWrap sx={{ flex: 1, mr: 1 }}>{board.name}</Typography>
            <Chip label={board.userRole} size="small" color={roleColor[board.userRole]} />
          </Box>

          {board.description && (
            <Typography variant="body2" color="text.secondary" sx={{ mb: 2, display: '-webkit-box', WebkitLineClamp: 2, WebkitBoxOrient: 'vertical', overflow: 'hidden' }}>
              {board.description}
            </Typography>
          )}

          <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5, mt: 'auto' }}>
            <GroupIcon fontSize="small" sx={{ color: 'text.disabled' }} />
            <Typography variant="caption" color="text.disabled">{board.memberCount} member{board.memberCount !== 1 ? 's' : ''}</Typography>
          </Box>
        </CardContent>
      </CardActionArea>
    </Card>
  );
}
