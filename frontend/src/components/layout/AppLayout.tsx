import { Outlet, useNavigate } from 'react-router-dom';
import {
  AppBar, Avatar, Box, IconButton, Menu, MenuItem,
  Toolbar, Tooltip, Typography,
} from '@mui/material';
import ViewKanbanIcon from '@mui/icons-material/ViewKanban';
import { useState } from 'react';
import { useAuth } from '../../contexts/AuthContext';

export default function AppLayout() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const [anchor, setAnchor] = useState<null | HTMLElement>(null);

  return (
    <Box sx={{ display: 'flex', flexDirection: 'column', minHeight: '100vh', bgcolor: 'background.default' }}>
      <AppBar position="static" elevation={0} sx={{ bgcolor: 'background.paper', borderBottom: '1px solid', borderColor: 'divider' }}>
        <Toolbar>
          <IconButton edge="start" onClick={() => navigate('/')} sx={{ mr: 1 }}>
            <ViewKanbanIcon sx={{ color: 'primary.main' }} />
          </IconButton>
          <Typography
            variant="h6"
            sx={{ flexGrow: 1, cursor: 'pointer', color: 'text.primary' }}
            onClick={() => navigate('/')}
          >
            KanbanApp
          </Typography>

          <Tooltip title={user?.name ?? ''}>
            <IconButton onClick={e => setAnchor(e.currentTarget)} sx={{ p: 0 }}>
              <Avatar src={user?.avatarUrl} alt={user?.name} sx={{ width: 36, height: 36 }}>
                {user?.name?.[0]}
              </Avatar>
            </IconButton>
          </Tooltip>

          <Menu anchorEl={anchor} open={Boolean(anchor)} onClose={() => setAnchor(null)}>
            <MenuItem disabled>
              <Typography variant="body2" color="text.secondary">{user?.email}</Typography>
            </MenuItem>
            <MenuItem onClick={() => { setAnchor(null); logout(); }}>Sign out</MenuItem>
          </Menu>
        </Toolbar>
      </AppBar>

      <Box sx={{ flex: 1 }}>
        <Outlet />
      </Box>
    </Box>
  );
}
