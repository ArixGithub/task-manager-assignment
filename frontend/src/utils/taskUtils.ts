import dayjs from 'dayjs';
import { TaskPriority, TaskStatus } from '../types';

export const PRIORITY_LABELS: Record<TaskPriority, string> = {
  [TaskPriority.Low]: 'Low',
  [TaskPriority.Medium]: 'Medium',
  [TaskPriority.High]: 'High',
};

export const STATUS_LABELS: Record<TaskStatus, string> = {
  [TaskStatus.Pending]: 'Pending',
  [TaskStatus.InProgress]: 'In Progress',
  [TaskStatus.Done]: 'Done',
  [TaskStatus.Cancelled]: 'Cancelled',
};

export const PRIORITY_COLORS: Record<TaskPriority, 'error' | 'warning' | 'success'> = {
  [TaskPriority.High]: 'error',
  [TaskPriority.Medium]: 'warning',
  [TaskPriority.Low]: 'success',
};

export const PRIORITY_ROW_COLORS: Record<TaskPriority, string> = {
  [TaskPriority.High]: '#ffebee',
  [TaskPriority.Medium]: '#fffde7',
  [TaskPriority.Low]: '#e8f5e9',
};

// Parse API date strings as UTC (backend returns DateTime without Z suffix)
export const parseUtc = (d: string) => dayjs(d.endsWith('Z') ? d : d + 'Z');

export const isTaskOverdue = (dueDate: string, status: TaskStatus) =>
  parseUtc(dueDate).isBefore(dayjs()) &&
  status !== TaskStatus.Done &&
  status !== TaskStatus.Cancelled;
