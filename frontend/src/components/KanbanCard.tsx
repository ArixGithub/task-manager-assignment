import { useSortable } from '@dnd-kit/sortable';
import { CSS } from '@dnd-kit/utilities';
import { Box, Card, CardContent, Chip, Typography, Tooltip } from '@mui/material';
import WarningAmberIcon from '@mui/icons-material/WarningAmber';
import type { Task } from '../types';
import { PRIORITY_COLORS, PRIORITY_LABELS, isTaskOverdue, parseUtc } from '../utils/taskUtils';

interface Props {
  task: Task;
  onEdit: (task: Task) => void;
  isOverlay?: boolean;
}

export default function KanbanCard({ task, onEdit, isOverlay = false }: Props) {
  const { attributes, listeners, setNodeRef, transform, transition, isDragging } = useSortable({ id: task.id });

  const overdue = isTaskOverdue(task.dueDate, task.status);

  return (
    <Card
      ref={setNodeRef}
      {...attributes}
      {...listeners}
      style={{ transform: CSS.Transform.toString(transform), transition, opacity: isDragging ? 0.35 : 1 }}
      onClick={() => onEdit(task)}
      sx={{
        mb: 1,
        cursor: isOverlay ? 'grabbing' : 'grab',
        boxShadow: isOverlay ? 6 : 1,
        '&:hover': { boxShadow: 3 },
        userSelect: 'none',
      }}
    >
      <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5, mb: 0.5 }}>
          {overdue && (
            <Tooltip title="Overdue">
              <WarningAmberIcon sx={{ fontSize: 14, flexShrink: 0 }} color="error" />
            </Tooltip>
          )}
          <Typography variant="body2" fontWeight={600} noWrap title={task.title}>
            {task.title}
          </Typography>
        </Box>

        <Typography variant="caption" color={overdue ? 'error' : 'text.secondary'} display="block" sx={{ mb: 0.5 }}>
          {parseUtc(task.dueDate).format('YYYY-MM-DD HH:mm')}
        </Typography>

        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 0.5, mb: 0.5 }}>
          <Chip label={PRIORITY_LABELS[task.priority]} color={PRIORITY_COLORS[task.priority]} size="small" />
          {task.tags.map((t) => (
            <Chip key={t.id} label={t.name} size="small" variant="outlined" />
          ))}
        </Box>

        {task.user && (
          <Typography variant="caption" color="text.secondary">
            {task.user.fullName}
          </Typography>
        )}
      </CardContent>
    </Card>
  );
}
