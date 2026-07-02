import { Box, Button, Card, CardContent, Typography, Alert } from '@mui/material';
import GoogleIcon from '@mui/icons-material/Google';
import ViewKanbanIcon from '@mui/icons-material/ViewKanban';
import { useAuth } from '../contexts/AuthContext';

interface Props { error?: string }

export default function LoginPage({ error }: Props) {
  const { login } = useAuth();

  return (
    <Box
      sx={{
        minHeight: '100vh',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        background: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)',
        p: 2,
      }}
    >
      <Card sx={{ maxWidth: 400, width: '100%', p: 2 }}>
        <CardContent sx={{ textAlign: 'center' }}>
          <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'center', gap: 1, mb: 3 }}>
            <ViewKanbanIcon sx={{ fontSize: 40, color: 'primary.main' }} />
            <Typography variant="h4" component="h1">KanbanApp</Typography>
          </Box>

          <Typography variant="body1" color="text.secondary" sx={{ mb: 4 }}>
            Collaborate in real time. Organize your work with beautiful Kanban boards.
          </Typography>

          {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}

          <Button
            variant="outlined"
            size="large"
            fullWidth
            startIcon={<GoogleIcon />}
            onClick={login}
            sx={{ py: 1.5, borderColor: 'divider', color: 'text.primary', '&:hover': { borderColor: 'primary.main' } }}
          >
            Sign in with Google
          </Button>
        </CardContent>
      </Card>
    </Box>
  );
}
