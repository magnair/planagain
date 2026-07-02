import { useState } from 'react';
import {
  Box, Button, Chip, CircularProgress, Dialog, DialogContent,
  DialogTitle, Divider, FormControl, IconButton, InputAdornment,
  InputLabel, MenuItem, Select, TextField, Tooltip, Typography,
} from '@mui/material';
import ContentCopyIcon from '@mui/icons-material/ContentCopy';
import CheckIcon from '@mui/icons-material/Check';
import DeleteIcon from '@mui/icons-material/Delete';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { invitesApi } from '../../api/invites';
import type { BoardRole } from '../../types';

interface Props {
  boardId: string;
  open: boolean;
  onClose: () => void;
}

interface CopyButtonProps {
  code: string;
  id: string;
  copiedId: string | null;
  onCopy: (code: string, id: string) => void;
}

function CopyButton({ code, id, copiedId, onCopy }: CopyButtonProps) {
  return (
    <Tooltip title={copiedId === id ? 'Copied!' : 'Copy'}>
      <IconButton size="small" onClick={() => onCopy(code, id)}>
        {copiedId === id
          ? <CheckIcon fontSize="small" color="success" />
          : <ContentCopyIcon fontSize="small" />}
      </IconButton>
    </Tooltip>
  );
}

export default function ShareDialog({ boardId, open, onClose }: Props) {
  const queryClient = useQueryClient();
  const [role, setRole] = useState<Exclude<BoardRole, 'Owner'>>('Editor');
  const [copiedId, setCopiedId] = useState<string | null>(null);

  const { data: invites = [], isLoading } = useQuery({
    queryKey: ['invites', boardId],
    queryFn: () => invitesApi.list(boardId),
    enabled: open,
  });

  const createMutation = useMutation({
    mutationFn: () => invitesApi.create(boardId, role),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['invites', boardId] }),
  });

  const revokeMutation = useMutation({
    mutationFn: (inviteId: string) => invitesApi.revoke(boardId, inviteId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['invites', boardId] }),
  });

  const copyCode = async (code: string, id: string) => {
    await navigator.clipboard.writeText(code);
    setCopiedId(id);
    setTimeout(() => setCopiedId(null), 2000);
  };

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Share Board</DialogTitle>
      <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: '8px !important' }}>
        <Typography variant="body2" color="text.secondary">
          Generate an invite code and send it to the people you want to invite. They enter it on the boards page to join.
        </Typography>

        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
          <FormControl size="small" sx={{ minWidth: 120 }}>
            <InputLabel>Role</InputLabel>
            <Select
              label="Role"
              value={role}
              onChange={e => setRole(e.target.value as Exclude<BoardRole, 'Owner'>)}
            >
              <MenuItem value="Editor">Editor</MenuItem>
              <MenuItem value="Viewer">Viewer</MenuItem>
            </Select>
          </FormControl>
          <Button
            variant="contained"
            onClick={() => createMutation.mutate()}
            disabled={createMutation.isPending}
          >
            {createMutation.isPending ? 'Generating…' : 'Generate code'}
          </Button>
        </Box>

        {createMutation.data && (
          <TextField
            value={createMutation.data.code}
            size="small"
            label="New invite code"
            slotProps={{
              input: {
                readOnly: true,
                sx: { fontFamily: 'monospace', letterSpacing: 3, fontWeight: 600 },
                endAdornment: (
                  <InputAdornment position="end">
                    <CopyButton code={createMutation.data.code} id={createMutation.data.id} copiedId={copiedId} onCopy={copyCode} />
                  </InputAdornment>
                ),
              },
            }}
          />
        )}

        {isLoading ? (
          <Box sx={{ display: 'flex', justifyContent: 'center', py: 2 }}>
            <CircularProgress size={24} />
          </Box>
        ) : invites.length > 0 ? (
          <>
            <Divider />
            <Typography variant="subtitle2" color="text.secondary">Active codes</Typography>
            {invites.map(invite => (
              <Box key={invite.id} sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                <Typography sx={{ fontFamily: 'monospace', letterSpacing: 2, flex: 1, fontSize: '0.95rem' }}>
                  {invite.code}
                </Typography>
                <Chip label={invite.role} size="small" variant="outlined" />
                <CopyButton code={invite.code} id={invite.id} copiedId={copiedId} onCopy={copyCode} />
                <Tooltip title="Revoke">
                  <IconButton
                    size="small"
                    color="error"
                    onClick={() => revokeMutation.mutate(invite.id)}
                    disabled={revokeMutation.isPending}
                  >
                    <DeleteIcon fontSize="small" />
                  </IconButton>
                </Tooltip>
              </Box>
            ))}
          </>
        ) : null}
      </DialogContent>
    </Dialog>
  );
}
