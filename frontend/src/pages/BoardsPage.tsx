import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Box, Button, CircularProgress, Container, Grid, TextField, Typography,
} from '@mui/material';
import AddIcon from '@mui/icons-material/Add';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { boardsApi } from '../api/boards';
import { invitesApi } from '../api/invites';
import BoardCard from '../components/boards/BoardCard';
import CreateBoardDialog from '../components/boards/CreateBoardDialog';

export default function BoardsPage() {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [createOpen, setCreateOpen] = useState(false);
  const [joinCode, setJoinCode] = useState('');
  const [joining, setJoining] = useState(false);
  const [joinError, setJoinError] = useState('');

  const { data: boards, isLoading } = useQuery({
    queryKey: ['boards'],
    queryFn: boardsApi.list,
  });

  const handleJoin = async () => {
    const code = joinCode.trim().toUpperCase();
    if (!code) return;
    setJoining(true);
    setJoinError('');
    try {
      const board = await invitesApi.redeem(code);
      queryClient.invalidateQueries({ queryKey: ['boards'] });
      navigate(`/boards/${board.id}`);
    } catch {
      setJoinError('Invalid invite code. Please check and try again.');
    } finally {
      setJoining(false);
    }
  };

  return (
    <Container maxWidth="lg" sx={{ py: 4 }}>
      <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', mb: 4 }}>
        <Typography variant="h5">My Boards</Typography>
        <Button variant="contained" startIcon={<AddIcon />} onClick={() => setCreateOpen(true)}>
          New Board
        </Button>
      </Box>

      {isLoading ? (
        <Box sx={{ display: 'flex', justifyContent: 'center', mt: 8 }}>
          <CircularProgress />
        </Box>
      ) : boards?.length === 0 ? (
        <Box sx={{ textAlign: 'center', mt: 8 }}>
          <Typography color="text.secondary" variant="h6" gutterBottom>No boards yet</Typography>
          <Typography color="text.secondary">Create your first board to get started.</Typography>
        </Box>
      ) : (
        <Grid container spacing={3}>
          {boards?.map(board => (
            <Grid size={{ xs: 12, sm: 6, md: 4 }} key={board.id}>
              <BoardCard board={board} onClick={() => navigate(`/boards/${board.id}`)} />
            </Grid>
          ))}
        </Grid>
      )}

      <Box sx={{ mt: 6, p: 3, border: '1px solid', borderColor: 'divider', borderRadius: 2 }}>
        <Typography variant="subtitle1" gutterBottom sx={{ fontWeight: 500 }}>Join a board</Typography>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
          Enter an invite code to join someone else's board.
        </Typography>
        <Box sx={{ display: 'flex', gap: 1, alignItems: 'flex-start' }}>
          <TextField
            label="Invite code"
            value={joinCode}
            onChange={e => { setJoinCode(e.target.value.toUpperCase()); setJoinError(''); }}
            size="small"
            error={Boolean(joinError)}
            helperText={joinError || ' '}
            slotProps={{ htmlInput: { maxLength: 8, style: { fontFamily: 'monospace', letterSpacing: 3 } } }}
            onKeyDown={e => e.key === 'Enter' && handleJoin()}
          />
          <Button
            variant="contained"
            onClick={handleJoin}
            disabled={!joinCode.trim() || joining}
            sx={{ mt: '2px' }}
          >
            {joining ? 'Joining…' : 'Join'}
          </Button>
        </Box>
      </Box>

      <CreateBoardDialog
        open={createOpen}
        onClose={() => setCreateOpen(false)}
        onCreated={() => {
          setCreateOpen(false);
          queryClient.invalidateQueries({ queryKey: ['boards'] });
        }}
      />
    </Container>
  );
}
