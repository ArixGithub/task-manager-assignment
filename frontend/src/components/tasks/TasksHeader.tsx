import { Box, Button, Divider, Typography } from '@mui/material';

interface Props {
  onNewTask: () => void;
}

export default function TasksHeader({ onNewTask }: Props) {
  return (
    <>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
        <Typography variant="h5">Task Manager</Typography>
        <Button variant="contained" onClick={onNewTask}>+ New Task</Button>
      </Box>
      <Divider sx={{ mb: 2 }} />
    </>
  );
}
