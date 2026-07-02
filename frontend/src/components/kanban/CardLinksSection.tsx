import { useState } from 'react';
import {
  Box, Button, IconButton, Link, TextField, Typography,
} from '@mui/material';
import AddIcon from '@mui/icons-material/Add';
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined';
import LinkIcon from '@mui/icons-material/Link';
import OpenInNewIcon from '@mui/icons-material/OpenInNew';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { cardLinksApi } from '../../api/cardLinks';

interface Props {
  cardId: string;
  canEdit: boolean;
}

export default function CardLinksSection({ cardId, canEdit }: Props) {
  const queryClient = useQueryClient();
  const [url, setUrl] = useState('');
  const [title, setTitle] = useState('');
  const [adding, setAdding] = useState(false);

  const { data: links = [] } = useQuery({
    queryKey: ['cardLinks', cardId],
    queryFn: () => cardLinksApi.list(cardId),
  });

  const invalidate = () => queryClient.invalidateQueries({ queryKey: ['cardLinks', cardId] });

  const createMutation = useMutation({
    mutationFn: () => cardLinksApi.create(cardId, url.trim(), title.trim() || undefined),
    onSuccess: invalidate,
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => cardLinksApi.delete(id),
    onSuccess: invalidate,
  });

  const handleAdd = async () => {
    if (!url.trim()) return;
    await createMutation.mutateAsync();
    setUrl('');
    setTitle('');
    setAdding(false);
  };

  return (
    <Box>
      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 1 }}>
        <LinkIcon fontSize="small" color="action" />
        <Typography variant="subtitle2" sx={{ flex: 1 }}>
          Links {links.length > 0 && `(${links.length})`}
        </Typography>
      </Box>

      {links.map(link => (
        <Box key={link.id} sx={{ display: 'flex', alignItems: 'center', gap: 0.5, py: 0.5 }}>
          <OpenInNewIcon fontSize="small" sx={{ color: 'action.active', flexShrink: 0 }} />
          <Link href={link.url} target="_blank" rel="noopener noreferrer" underline="hover" variant="body2" sx={{ flex: 1, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
            {link.title || link.url}
          </Link>
          {canEdit && (
            <IconButton size="small" onClick={() => deleteMutation.mutate(link.id)} sx={{ opacity: 0.4, '&:hover': { opacity: 1, color: 'error.main' } }}>
              <DeleteOutlinedIcon fontSize="small" />
            </IconButton>
          )}
        </Box>
      ))}

      {canEdit && (
        <Box sx={{ mt: 1 }}>
          {adding ? (
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
              <TextField
                size="small"
                label="URL"
                placeholder="https://…"
                value={url}
                onChange={e => setUrl(e.target.value)}
                autoFocus
                fullWidth
                slotProps={{ htmlInput: { maxLength: 2000 } }}
              />
              <TextField
                size="small"
                label="Title (optional)"
                value={title}
                onChange={e => setTitle(e.target.value)}
                fullWidth
                slotProps={{ htmlInput: { maxLength: 200 } }}
                onKeyDown={e => { if (e.key === 'Enter') handleAdd(); if (e.key === 'Escape') setAdding(false); }}
              />
              <Box sx={{ display: 'flex', gap: 1 }}>
                <Button size="small" variant="contained" onClick={handleAdd} disabled={!url.trim()}>Add</Button>
                <Button size="small" onClick={() => { setAdding(false); setUrl(''); setTitle(''); }}>Cancel</Button>
              </Box>
            </Box>
          ) : (
            <Button size="small" startIcon={<AddIcon />} onClick={() => setAdding(true)} sx={{ color: 'text.secondary' }}>
              Add link
            </Button>
          )}
        </Box>
      )}
    </Box>
  );
}
