import { useState, useEffect } from 'react';
import { Box, Divider, Drawer, Tab, Tabs, Typography } from '@mui/material';
import { useDispatch, useSelector } from 'react-redux';
import type { RootState } from '../store/store';
import { setPage } from '../store/slices/filterSlice';
import { useGetTasksQuery, useCreateTaskMutation, useUpdateTaskMutation, useDeleteTaskMutation } from '../store/api/tasksApi';
import { toast } from 'react-toastify';
import TaskForm, { type TaskSaveData } from '../components/TaskForm';
import KanbanBoard from '../components/KanbanBoard';
import TasksHeader from '../components/tasks/TasksHeader';
import TasksFilterBar from '../components/tasks/TasksFilterBar';
import TasksTable from '../components/tasks/TasksTable';
import type { Task } from '../types';

export default function TasksPage() {
  const dispatch = useDispatch();
  const filter = useSelector((s: RootState) => s.filter);
  const [view, setView] = useState<'table' | 'board'>('board');

  const { data, isLoading, isError } = useGetTasksQuery({
    page: filter.page,
    pageSize: filter.pageSize,
    tagId: filter.tagId,
    priority: filter.priority,
    status: filter.status,
  });

  const [createTask] = useCreateTaskMutation();
  const [updateTask] = useUpdateTaskMutation();
  const [deleteTask] = useDeleteTaskMutation();

  const [drawerOpen, setDrawerOpen] = useState(false);
  const [editingTask, setEditingTask] = useState<Task | undefined>(undefined);
  const [isFormDirty, setIsFormDirty] = useState(false);

  const openCreate = () => { setEditingTask(undefined); setDrawerOpen(true); };
  const openEdit = (task: Task) => { setEditingTask(task); setDrawerOpen(true); };
  const closeDrawer = () => {
    if (isFormDirty && !window.confirm('You have unsaved changes. Close anyway?')) return;
    setDrawerOpen(false);
  };

  const handleSave = async (formData: TaskSaveData) => {
    try {
      if (editingTask) {
        await updateTask({ id: editingTask.id, body: formData }).unwrap();
        toast.success('Task updated.');
      } else {
        await createTask(formData).unwrap();
        toast.success('Task created.');
      }
      closeDrawer();
    } catch (err: unknown) {
      const e = err as { data?: { error?: string; title?: string } };
      const msg = e?.data?.error ?? e?.data?.title ?? 'Failed to save task.';
      toast.error(msg);
    }
  };

  const handleDelete = async (id: number) => {
    try {
      await deleteTask(id).unwrap();
      toast.success('Task deleted.');
    } catch {
      toast.error('Failed to delete task.');
    }
  };

  const totalPages = data ? Math.ceil(data.totalCount / filter.pageSize) : 1;

  useEffect(() => {
    if (isError) toast.error('Failed to load tasks.');
  }, [isError]);

  return (
    <Box sx={{ p: 3 }}>
      <TasksHeader onNewTask={openCreate} />
      <TasksFilterBar />
      <Divider sx={{ mb: 2 }} />

      <Tabs value={view} onChange={(_, v) => setView(v)} sx={{ mb: 2 }}>
        <Tab label="Board" value="board" />
        <Tab label="Table" value="table" />
      </Tabs>

      {view === 'table' ? (
        <TasksTable
          items={data?.items ?? []}
          isLoading={isLoading}
          page={filter.page}
          totalPages={totalPages}
          onPageChange={(p) => dispatch(setPage(p))}
          onEdit={openEdit}
          onDelete={handleDelete}
        />
      ) : (
        <KanbanBoard
          filter={{ tagId: filter.tagId, priority: filter.priority, status: filter.status }}
          onEdit={openEdit}
        />
      )}

      <Drawer anchor="right" open={drawerOpen} onClose={closeDrawer}>
        <Box sx={{ width: 420, overflowY: 'auto' }}>
          <Typography variant="h6" sx={{ p: 2, pb: 0 }}>
            {editingTask ? 'Edit Task' : 'New Task'}
          </Typography>
          <TaskForm task={editingTask} onSave={handleSave} onCancel={closeDrawer} onDirtyChange={setIsFormDirty} />
        </Box>
      </Drawer>
    </Box>
  );
}
