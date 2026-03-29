import { useState } from 'react';
import {
  Box, Chip, IconButton, Pagination, Paper, Table, TableBody,
  TableCell, TableContainer, TableHead, TableRow, Tooltip,
} from '@mui/material';
import ArrowUpwardIcon from '@mui/icons-material/ArrowUpward';
import ArrowDownwardIcon from '@mui/icons-material/ArrowDownward';
import EditIcon from '@mui/icons-material/Edit';
import DeleteIcon from '@mui/icons-material/Delete';
import WarningAmberIcon from '@mui/icons-material/WarningAmber';
import type { Task } from '../../types';
import {
  PRIORITY_COLORS, PRIORITY_LABELS, PRIORITY_ROW_COLORS,
  STATUS_LABELS, isTaskOverdue, parseUtc,
} from '../../utils/taskUtils';

type SortField = 'title' | 'dueDate' | 'priority' | 'status';
const STRING_FIELDS: SortField[] = ['title', 'dueDate'];
const COLUMN_HEADERS: [SortField, string][] = [
  ['title', 'Title'],
  ['dueDate', 'Due Date'],
  ['priority', 'Priority'],
  ['status', 'Status'],
];

interface Props {
  items: Task[];
  isLoading: boolean;
  page: number;
  totalPages: number;
  onPageChange: (page: number) => void;
  onEdit: (task: Task) => void;
  onDelete: (id: number) => void;
}

export default function TasksTable({ items, isLoading, page, totalPages, onPageChange, onEdit, onDelete }: Props) {
  const [sort, setSort] = useState<{ field: SortField | null; dir: 'asc' | 'desc' }>({ field: null, dir: 'asc' });

  function toggleSort(field: SortField) {
    setSort((prev) =>
      prev.field === field
        ? { field, dir: prev.dir === 'asc' ? 'desc' : 'asc' }
        : { field, dir: 'asc' }
    );
  }

  function getSortedItems(rows: Task[]) {
    if (!sort.field) return rows;
    const field = sort.field;
    return [...rows].sort((a, b) => {
      const cmp = STRING_FIELDS.includes(field)
        ? (a[field] as string).localeCompare(b[field] as string)
        : (a[field] as number) - (b[field] as number);
      return sort.dir === 'asc' ? cmp : -cmp;
    });
  }

  return (
    <>
      <TableContainer component={Paper}>
        <Table size="small">
          <TableHead>
            <TableRow sx={{ backgroundColor: '#fafafa' }}>
              {COLUMN_HEADERS.map(([field, label]) => (
                <TableCell
                  key={field}
                  onClick={() => toggleSort(field)}
                  sx={{ cursor: 'pointer', userSelect: 'none', whiteSpace: 'nowrap' }}
                >
                  <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                    {label}
                    {sort.field === field
                      ? sort.dir === 'asc'
                        ? <ArrowUpwardIcon sx={{ fontSize: 14 }} />
                        : <ArrowDownwardIcon sx={{ fontSize: 14 }} />
                      : <ArrowUpwardIcon sx={{ fontSize: 14, opacity: 0.2 }} />}
                  </Box>
                </TableCell>
              ))}
              <TableCell>Tags</TableCell>
              <TableCell>Actions</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {isLoading ? (
              <TableRow>
                <TableCell colSpan={6} align="center">Loading...</TableCell>
              </TableRow>
            ) : getSortedItems(items).map((task) => (
              <TableRow
                key={task.id}
                onClick={() => onEdit(task)}
                sx={{
                  backgroundColor: PRIORITY_ROW_COLORS[task.priority],
                  cursor: 'pointer',
                  '&:hover': { filter: 'brightness(0.93)' },
                }}
              >
                <TableCell>
                  <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                    {isTaskOverdue(task.dueDate, task.status) && (
                      <Tooltip title="Overdue">
                        <WarningAmberIcon fontSize="small" color="error" />
                      </Tooltip>
                    )}
                    {task.title}
                  </Box>
                </TableCell>
                <TableCell>{parseUtc(task.dueDate).format('YYYY-MM-DD HH:mm')}</TableCell>
                <TableCell>
                  <Chip label={PRIORITY_LABELS[task.priority]} color={PRIORITY_COLORS[task.priority]} size="small" />
                </TableCell>
                <TableCell>{STATUS_LABELS[task.status]}</TableCell>
                <TableCell>
                  {task.tags.map((t) => <Chip key={t.id} label={t.name} size="small" sx={{ mr: 0.5 }} />)}
                </TableCell>
                <TableCell onClick={(e) => e.stopPropagation()}>
                  <Tooltip title="Edit">
                    <IconButton size="small" onClick={() => onEdit(task)}><EditIcon fontSize="small" /></IconButton>
                  </Tooltip>
                  <Tooltip title="Delete">
                    <IconButton size="small" color="error" onClick={() => onDelete(task.id)}>
                      <DeleteIcon fontSize="small" />
                    </IconButton>
                  </Tooltip>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>

      <Box sx={{ display: 'flex', justifyContent: 'center', mt: 2 }}>
        <Pagination count={totalPages} page={page} onChange={(_, p) => onPageChange(p)} color="primary" />
      </Box>
    </>
  );
}
