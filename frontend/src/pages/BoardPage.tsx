import { useCallback, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import {
  Box, Button, CircularProgress, IconButton,
  Tooltip, Typography, useMediaQuery, useTheme,
} from '@mui/material';
import ArrowBackIcon from '@mui/icons-material/ArrowBack';
import GroupIcon from '@mui/icons-material/Group';
import ShareIcon from '@mui/icons-material/Share';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { boardsApi } from '../api/boards';
import { columnsApi } from '../api/columns';
import { cardsApi } from '../api/cards';
import { swimlanesApi } from '../api/swimlanes';
import KanbanBoardWithSwimlanes from '../components/kanban/KanbanBoardWithSwimlanes';
import MobileKanbanBoard from '../components/kanban/MobileKanbanBoard';
import ShareDialog from '../components/boards/ShareDialog';
import MembersDialog from '../components/boards/MembersDialog';
import EditBoardDialog from '../components/boards/EditBoardDialog';
import { useSignalR } from '../hooks/useSignalR';
import type { Card, Column, Swimlane } from '../types';

export default function BoardPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const theme = useTheme();
  const isMobile = useMediaQuery(theme.breakpoints.down('md'));
  const [shareOpen, setShareOpen] = useState(false);
  const [membersOpen, setMembersOpen] = useState(false);
  const [editBoardOpen, setEditBoardOpen] = useState(false);

  const { data: board } = useQuery({
    queryKey: ['board', id],
    queryFn: () => boardsApi.get(id!),
    enabled: Boolean(id),
  });

  const { data: columns = [], isLoading } = useQuery({
    queryKey: ['columns', id],
    queryFn: () => columnsApi.list(id!),
    enabled: Boolean(id),
  });

  const cardQueries = useQuery({
    queryKey: ['allCards', id],
    queryFn: async () => {
      const cols = await columnsApi.list(id!);
      const results = await Promise.all(cols.map(c => cardsApi.list(c.id)));
      return Object.fromEntries(cols.map((c, i) => [c.id, results[i]])) as Record<string, Card[]>;
    },
    enabled: Boolean(id),
  });

  const [localColumns, setLocalColumns] = useState<Column[]>([]);
  const [localCards, setLocalCards] = useState<Record<string, Card[]>>({});
  const [localSwimlanes, setLocalSwimlanes] = useState<Swimlane[]>([]);

  const { data: swimlanes = [] } = useQuery({
    queryKey: ['swimlanes', id],
    queryFn: () => swimlanesApi.list(id!),
    enabled: Boolean(id),
  });

  const effectiveColumns = localColumns.length ? localColumns : columns;
  const effectiveCards = Object.keys(localCards).length ? localCards : (cardQueries.data ?? {});
  const effectiveSwimlanes = localSwimlanes.length ? localSwimlanes : swimlanes;

  const invalidate = useCallback(() => {
    setLocalColumns([]);
    setLocalCards({});
    setLocalSwimlanes([]);
    queryClient.invalidateQueries({ queryKey: ['columns', id] });
    queryClient.invalidateQueries({ queryKey: ['allCards', id] });
    queryClient.invalidateQueries({ queryKey: ['swimlanes', id] });
  }, [queryClient, id]);

  useSignalR(id, {
    CardCreated: invalidate,
    CardUpdated: invalidate,
    CardDeleted: invalidate,
    CardMoved: invalidate,
    ColumnCreated: invalidate,
    ColumnUpdated: invalidate,
    ColumnDeleted: invalidate,
    ColumnsReordered: invalidate,
    SwimlaneCreated: invalidate,
    SwimlaneUpdated: invalidate,
    SwimlaneDeleted: invalidate,
    SwimlanesReordered: invalidate,
  });

  if (isLoading || cardQueries.isLoading) {
    return (
      <Box sx={{ display: 'flex', justifyContent: 'center', alignItems: 'center', height: '80vh' }}>
        <CircularProgress />
      </Box>
    );
  }

  return (
    <Box sx={{ height: 'calc(100vh - 64px)', display: 'flex', flexDirection: 'column' }}>
      <Box sx={{ px: 3, py: 2, display: 'flex', alignItems: 'center', gap: 1, borderBottom: '1px solid', borderColor: 'divider', bgcolor: 'background.paper' }}>
        <IconButton size="small" onClick={() => navigate('/')}><ArrowBackIcon /></IconButton>
        <Typography
          variant="h6"
          sx={{ flex: 1, cursor: board?.userRole !== 'Viewer' ? 'pointer' : 'default', '&:hover': board?.userRole !== 'Viewer' ? { textDecoration: 'underline' } : {} }}
          onClick={() => { if (board?.userRole !== 'Viewer') setEditBoardOpen(true); }}
        >
          {board?.name}
        </Typography>
        <Tooltip title="Members">
          <Button startIcon={<GroupIcon />} variant="outlined" size="small" onClick={() => setMembersOpen(true)}>
            {board?.memberCount} member{(board?.memberCount ?? 0) !== 1 ? 's' : ''}
          </Button>
        </Tooltip>
        {board?.userRole === 'Owner' && (
          <Button startIcon={<ShareIcon />} variant="outlined" size="small" onClick={() => setShareOpen(true)}>
            Share
          </Button>
        )}
      </Box>

      <Box sx={{ flex: 1, overflow: 'hidden', position: 'relative' }}>
        {isMobile ? (
          <MobileKanbanBoard
            boardId={id!}
            columns={effectiveColumns}
            cards={effectiveCards}
            canEdit={board?.userRole !== 'Viewer'}
            onColumnsChange={setLocalColumns}
            onCardsChange={setLocalCards}
            onRefresh={invalidate}
          />
        ) : (
          <KanbanBoardWithSwimlanes
            boardId={id!}
            columns={effectiveColumns}
            swimlanes={effectiveSwimlanes}
            cards={effectiveCards}
            canEdit={board?.userRole !== 'Viewer'}
            onSwimlanesChange={setLocalSwimlanes}
            onColumnsChange={setLocalColumns}
            onRefresh={invalidate}
          />
        )}
      </Box>

      {id && board?.userRole === 'Owner' && (
        <ShareDialog boardId={id} open={shareOpen} onClose={() => setShareOpen(false)} />
      )}

      {id && (
        <MembersDialog boardId={id} open={membersOpen} onClose={() => setMembersOpen(false)} isOwner={board?.userRole === 'Owner'} />
      )}

      {id && board && board.userRole !== 'Viewer' && (
        <EditBoardDialog
          boardId={id}
          name={board.name}
          description={board.description}
          open={editBoardOpen}
          onClose={() => setEditBoardOpen(false)}
        />
      )}
    </Box>
  );
}
