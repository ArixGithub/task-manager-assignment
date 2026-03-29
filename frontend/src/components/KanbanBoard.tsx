import { useEffect, useRef, useState } from 'react';
import {
  DndContext,
  DragOverlay,
  PointerSensor,
  closestCorners,
  useSensor,
  useSensors,
  useDroppable,
  type DragEndEvent,
  type DragOverEvent,
  type DragStartEvent,
} from '@dnd-kit/core';
import { SortableContext, arrayMove, verticalListSortingStrategy } from '@dnd-kit/sortable';
import { Box, Paper, Typography, CircularProgress } from '@mui/material';
import { toast } from 'react-toastify';
import { useGetBoardTasksQuery, useUpdateTaskMutation } from '../store/api/tasksApi';
import KanbanCard from './KanbanCard';
import type { Task } from '../types';
import { TaskStatus } from '../types';

const COLUMNS: { status: TaskStatus; label: string; bg: string; headerColor: string }[] = [
  { status: TaskStatus.Pending,    label: 'Pending',     bg: '#e3f2fd', headerColor: '#1565c0' },
  { status: TaskStatus.InProgress, label: 'In Progress', bg: '#f3e5f5', headerColor: '#6a1b9a' },
  { status: TaskStatus.Done,       label: 'Done',        bg: '#e8f5e9', headerColor: '#2e7d32' },
  { status: TaskStatus.Cancelled,  label: 'Cancelled',   bg: '#f5f5f5', headerColor: '#616161' },
];

function groupByStatus(tasks: Task[]): Record<TaskStatus, Task[]> {
  const groups: Record<TaskStatus, Task[]> = {
    [TaskStatus.Pending]: [],
    [TaskStatus.InProgress]: [],
    [TaskStatus.Done]: [],
    [TaskStatus.Cancelled]: [],
  };
  for (const t of tasks) groups[t.status].push(t);
  return groups;
}

function cloneColumns(cols: Record<TaskStatus, Task[]>): Record<TaskStatus, Task[]> {
  return Object.fromEntries(Object.entries(cols).map(([k, v]) => [k, [...v]])) as Record<TaskStatus, Task[]>;
}

interface ColumnProps {
  status: TaskStatus;
  label: string;
  bg: string;
  headerColor: string;
  tasks: Task[];
  onEdit: (task: Task) => void;
}

function KanbanColumn({ status, label, bg, headerColor, tasks, onEdit }: ColumnProps) {
  const { setNodeRef } = useDroppable({ id: `col-${status}` });
  return (
    <Box sx={{ flex: 1, minWidth: 0, display: 'flex', flexDirection: 'column' }}>
      <Paper sx={{ p: 1.5, mb: 1, backgroundColor: headerColor, borderRadius: 1, flexShrink: 0 }} elevation={2}>
        <Typography variant="subtitle2" fontWeight={700} color="white">
          {label} ({tasks.length})
        </Typography>
      </Paper>
      <Box ref={setNodeRef} sx={{ flex: 1, minHeight: 0, backgroundColor: bg, borderRadius: 1, p: 1, overflowY: 'auto' }}>
        <SortableContext items={tasks.map((t) => t.id)} strategy={verticalListSortingStrategy}>
          {tasks.map((task) => (
            <KanbanCard key={task.id} task={task} onEdit={onEdit} />
          ))}
        </SortableContext>
      </Box>
    </Box>
  );
}

interface Props {
  filter: { tagId?: number; priority?: number; status?: number };
  onEdit: (task: Task) => void;
}

export default function KanbanBoard({ filter, onEdit }: Props) {
  const { data: tasks = [], isLoading } = useGetBoardTasksQuery({
    tagId: filter.tagId,
    priority: filter.priority,
    status: filter.status,
  });

  const [updateTask] = useUpdateTaskMutation();
  const [columns, setColumns] = useState<Record<TaskStatus, Task[]>>(groupByStatus(tasks));
  const [activeTask, setActiveTask] = useState<Task | null>(null);

  // Refs survive re-renders and avoid stale closures in drag handlers
  const snapshotRef = useRef<Record<TaskStatus, Task[]> | null>(null);     // columns at drag start (for revert)
  const originalStatusRef = useRef<TaskStatus | null>(null);               // status at drag start
  const currentStatusRef = useRef<TaskStatus | null>(null);                // updated live in onDragOver
  const wasDragging = useRef(false);

  useEffect(() => {
    setColumns(groupByStatus(tasks));
  }, [tasks]);

  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 5 } })
  );

  function findInColumns(id: number, cols: Record<TaskStatus, Task[]>) {
    for (const [status, col] of Object.entries(cols)) {
      const index = col.findIndex((t) => t.id === id);
      if (index !== -1) return { task: col[index], status: Number(status) as TaskStatus, index };
    }
    return null;
  }

  function resetDragRefs() {
    snapshotRef.current = null;
    originalStatusRef.current = null;
    currentStatusRef.current = null;
  }

  function onDragStart({ active }: DragStartEvent) {
    wasDragging.current = true;
    const found = findInColumns(active.id as number, columns);
    if (!found) return;
    setActiveTask(found.task);
    snapshotRef.current = cloneColumns(columns);
    originalStatusRef.current = found.status;
    currentStatusRef.current = found.status;
  }

  // Live preview: move card into destination column while dragging
  function onDragOver({ active, over }: DragOverEvent) {
    if (!over) return;

    const activeId = active.id as number;
    const overId = over.id;

    // Determine target status
    let targetStatus: TaskStatus;
    if (typeof overId === 'string' && overId.startsWith('col-')) {
      targetStatus = parseInt(overId.replace('col-', '')) as TaskStatus;
    } else {
      const overFound = findInColumns(overId as number, columns);
      if (!overFound) return;
      targetStatus = overFound.status;
    }

    // Only handle cross-column moves; within-column is handled by SortableContext
    if (currentStatusRef.current === targetStatus) return;

    currentStatusRef.current = targetStatus;

    setColumns((prev) => {
      const activeFound = findInColumns(activeId, prev);
      if (!activeFound) return prev;

      const updatedTask: Task = { ...activeFound.task, status: targetStatus };
      const newSourceCol = prev[activeFound.status].filter((t) => t.id !== activeId);
      const newTargetCol = [...prev[targetStatus]];

      if (typeof overId === 'number') {
        const overIdx = newTargetCol.findIndex((t) => t.id === overId);
        newTargetCol.splice(overIdx >= 0 ? overIdx : newTargetCol.length, 0, updatedTask);
      } else {
        newTargetCol.push(updatedTask);
      }

      return { ...prev, [activeFound.status]: newSourceCol, [targetStatus]: newTargetCol };
    });
  }

  function onDragEnd({ active, over }: DragEndEvent) {
    setActiveTask(null);
    setTimeout(() => { wasDragging.current = false; }, 0);

    if (!over) {
      // Dropped outside — revert
      if (snapshotRef.current) setColumns(snapshotRef.current);
      resetDragRefs();
      return;
    }

    const activeId = active.id as number;
    const overId = over.id;

    // currentStatusRef is the reliable source — columns state may be stale here
    const currentStatus = currentStatusRef.current ?? originalStatusRef.current!;

    // Within-column reorder
    if (typeof overId === 'number' && currentStatus === originalStatusRef.current) {
      setColumns((prev) => {
        const col = prev[currentStatus];
        const oldIdx = col.findIndex((t) => t.id === activeId);
        const newIdx = col.findIndex((t) => t.id === overId);
        if (oldIdx === -1 || newIdx === -1 || oldIdx === newIdx) return prev;
        return { ...prev, [currentStatus]: arrayMove(col, oldIdx, newIdx) };
      });
      resetDragRefs();
      return;
    }

    // Cross-column: columns state already updated by onDragOver — just call the API
    if (currentStatus !== originalStatusRef.current) {
      // Read the original task data from the snapshot (before any drag modifications)
      const originalTask = snapshotRef.current
        ? findInColumns(activeId, snapshotRef.current)?.task
        : null;

      if (originalTask) {
        updateTask({
          id: originalTask.id,
          body: {
            title: originalTask.title,
            description: originalTask.description,
            dueDate: originalTask.dueDate,
            priority: originalTask.priority,
            status: currentStatus,
            userId: originalTask.userId,
            tagIds: originalTask.tags.map((t) => t.id),
          },
        })
          .unwrap()
          .catch(() => {
            toast.error('Failed to update task status.');
            if (snapshotRef.current) setColumns(snapshotRef.current);
          });
      }
    }

    resetDragRefs();
  }

  function onDragCancel() {
    setActiveTask(null);
    setTimeout(() => { wasDragging.current = false; }, 0);
    if (snapshotRef.current) setColumns(snapshotRef.current);
    resetDragRefs();
  }

  const handleEdit = (task: Task) => {
    if (wasDragging.current) return;
    onEdit(task);
  };

  if (isLoading) return <Box sx={{ display: 'flex', justifyContent: 'center', p: 4 }}><CircularProgress /></Box>;

  return (
    <DndContext
      sensors={sensors}
      collisionDetection={closestCorners}
      onDragStart={onDragStart}
      onDragOver={onDragOver}
      onDragEnd={onDragEnd}
      onDragCancel={onDragCancel}
    >
      <Box sx={{ display: 'flex', gap: 2, height: 'calc(100vh - 310px)', alignItems: 'stretch' }}>
        {COLUMNS.map((col) => (
          <KanbanColumn key={col.status} {...col} tasks={columns[col.status]} onEdit={handleEdit} />
        ))}
      </Box>

      <DragOverlay>
        {activeTask ? <KanbanCard task={activeTask} onEdit={handleEdit} isOverlay /> : null}
      </DragOverlay>
    </DndContext>
  );
}
