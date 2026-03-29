export const TaskPriority = {
  Low: 0,
  Medium: 1,
  High: 2,
} as const;
export type TaskPriority = (typeof TaskPriority)[keyof typeof TaskPriority];

export const TaskStatus = {
  Pending: 0,
  InProgress: 1,
  Done: 2,
  Cancelled: 3,
} as const;
export type TaskStatus = (typeof TaskStatus)[keyof typeof TaskStatus];

export interface User {
  id: number;
  fullName: string;
  telephone: string;
  email: string;
  createdAt: string;
}

export interface Tag {
  id: number;
  name: string;
}

export interface Task {
  id: number;
  title: string;
  description: string;
  dueDate: string;
  priority: TaskPriority;
  status: TaskStatus;
  userId: number;
  user: User | null;
  tags: Tag[];
  createdAt: string;
  updatedAt: string;
}

export interface PagedResponse<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface MultiTaggedTask {
  id: number;
  title: string;
  dueDate: string;
  priority: TaskPriority;
  status: TaskStatus;
  tagCount: number;
  tags: string;
}

export interface CreateTaskRequest {
  title: string;
  description: string;
  dueDate: string;
  priority: TaskPriority;
  status: TaskStatus;
  userId: number;
  tagIds: number[];
}

export interface CreateUserRequest {
  fullName: string;
  telephone: string;
  email: string;
}
