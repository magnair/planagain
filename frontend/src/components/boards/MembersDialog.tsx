import {
  Avatar, Box, Chip, CircularProgress, Dialog, DialogContent,
  DialogTitle, IconButton, List, ListItem, ListItemAvatar, ListItemText,
  Tooltip,
} from '@mui/material';
import PersonRemoveIcon from '@mui/icons-material/PersonRemove';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { boardsApi } from '../../api/boards';

interface Props {
  boardId: string;
  open: boolean;
  onClose: () => void;
  isOwner?: boolean;
}

export default function MembersDialog({ boardId, open, onClose, isOwner }: Props) {
  const queryClient = useQueryClient();
  const { data: members = [], isLoading } = useQuery({
    queryKey: ['members', boardId],
    queryFn: () => boardsApi.getMembers(boardId),
    enabled: open,
  });

  const removeMutation = useMutation({
    mutationFn: (userId: string) => boardsApi.removeMember(boardId, userId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['members', boardId] });
      queryClient.invalidateQueries({ queryKey: ['board', boardId] });
    },
  });

  return (
    <Dialog open={open} onClose={onClose} maxWidth="xs" fullWidth>
      <DialogTitle>Board Members</DialogTitle>
      <DialogContent>
        {isLoading ? (
          <Box sx={{ display: 'flex', justifyContent: 'center', py: 3 }}>
            <CircularProgress size={24} />
          </Box>
        ) : (
          <List disablePadding>
            {members.map(member => (
              <ListItem key={member.userId} disableGutters>
                <ListItemAvatar>
                  <Avatar src={member.avatarUrl} alt={member.name}>
                    {member.name?.[0]?.toUpperCase()}
                  </Avatar>
                </ListItemAvatar>
                <ListItemText primary={member.name} secondary={member.email} />
                <Chip
                  label={member.role}
                  size="small"
                  variant="outlined"
                  color={member.role === 'Owner' ? 'primary' : 'default'}
                />
                {isOwner && member.role !== 'Owner' && (
                  <Tooltip title="Remove member">
                    <IconButton
                      edge="end"
                      size="small"
                      color="error"
                      onClick={() => removeMutation.mutate(member.userId)}
                      sx={{ ml: 1 }}
                    >
                      <PersonRemoveIcon fontSize="small" />
                    </IconButton>
                  </Tooltip>
                )}
              </ListItem>
            ))}
          </List>
        )}
      </DialogContent>
    </Dialog>
  );
}
