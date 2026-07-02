import { useState } from 'react';
import {
  Button, Dialog, DialogActions, DialogContent,
  DialogTitle, TextField,
} from '@mui/material';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { boardsApi } from '../../api/boards';

interface Props {
  boardId: string;
  name: string;
  description?: string;
  open: boolean;
  onClose: () => void;
}

function EditBoardForm({ boardId, name, description, onClose }: Omit<Props, 'open'>) {
  const queryClient = useQueryClient();
  const [boardName, setBoardName] = useState(name);
  const [boardDescription, setBoardDescription] = useState(description ?? '');

  const mutation = useMutation({
    mutationFn: () => boardsApi.update(boardId, { name: boardName, description: boardDescription }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['board', boardId] });
      queryClient.invalidateQueries({ queryKey: ['boards'] });
      onClose();
    },
  });

  return (
    <>
      <DialogTitle>Edit Board</DialogTitle>
      <DialogContent>
        <TextField
          autoFocus
          label="Board Name"
          fullWidth
          margin="dense"
          value={boardName}
          onChange={e => setBoardName(e.target.value)}
        />
        <TextField
          label="Description"
          fullWidth
          margin="dense"
          multiline
          rows={3}
          value={boardDescription}
          onChange={e => setBoardDescription(e.target.value)}
        />
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button
          variant="contained"
          onClick={() => mutation.mutate()}
          disabled={!boardName.trim() || mutation.isPending}
        >
          Save
        </Button>
      </DialogActions>
    </>
  );
}

export default function EditBoardDialog({ boardId, name, description, open, onClose }: Props) {
  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      {open && (
        <EditBoardForm boardId={boardId} name={name} description={description} onClose={onClose} />
      )}
    </Dialog>
  );
}
