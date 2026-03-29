import { createApi, fetchBaseQuery } from '@reduxjs/toolkit/query/react';
import type { Task, PagedResponse, CreateTaskRequest, MultiTaggedTask } from '../../types';

export const tasksApi = createApi({
  reducerPath: 'tasksApi',
  baseQuery: fetchBaseQuery({ baseUrl: 'http://localhost:5290/api' }),
  tagTypes: ['Task'],
  endpoints: (builder) => ({
    getTasks: builder.query<
      PagedResponse<Task>,
      { page: number; pageSize: number; tagId?: number; priority?: number; status?: number }
    >({
      query: ({ page, pageSize, tagId, priority, status }) => {
        const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
        if (tagId !== undefined) params.append('tagId', String(tagId));
        if (priority !== undefined) params.append('priority', String(priority));
        if (status !== undefined) params.append('status', String(status));
        return `/tasks?${params}`;
      },
      providesTags: (result) =>
        result
          ? [...result.items.map(({ id }) => ({ type: 'Task' as const, id })), { type: 'Task', id: 'LIST' }]
          : [{ type: 'Task', id: 'LIST' }],
    }),

    getBoardTasks: builder.query<Task[], { tagId?: number; priority?: number; status?: number }>({
      query: ({ tagId, priority, status }) => {
        const params = new URLSearchParams();
        if (tagId !== undefined) params.append('tagId', String(tagId));
        if (priority !== undefined) params.append('priority', String(priority));
        if (status !== undefined) params.append('status', String(status));
        const qs = params.toString();
        return `/tasks/board${qs ? `?${qs}` : ''}`;
      },
      providesTags: (result) =>
        result
          ? [...result.map(({ id }) => ({ type: 'Task' as const, id })), { type: 'Task', id: 'BOARD' }]
          : [{ type: 'Task', id: 'BOARD' }],
    }),

    getTask: builder.query<Task, number>({
      query: (id) => `/tasks/${id}`,
      providesTags: (_result, _err, id) => [{ type: 'Task', id }],
    }),

    getMultiTagged: builder.query<MultiTaggedTask[], void>({
      query: () => '/tasks/multi-tagged',
    }),

    createTask: builder.mutation<Task, CreateTaskRequest>({
      query: (body) => ({ url: '/tasks', method: 'POST', body }),
      invalidatesTags: [{ type: 'Task', id: 'LIST' }, { type: 'Task', id: 'BOARD' }],
    }),

    updateTask: builder.mutation<Task, { id: number; body: CreateTaskRequest }>({
      query: ({ id, body }) => ({ url: `/tasks/${id}`, method: 'PUT', body }),
      invalidatesTags: (_result, _err, { id }) => [
        { type: 'Task', id },
        { type: 'Task', id: 'LIST' },
        { type: 'Task', id: 'BOARD' },
      ],
    }),

    deleteTask: builder.mutation<void, number>({
      query: (id) => ({ url: `/tasks/${id}`, method: 'DELETE' }),
      invalidatesTags: [{ type: 'Task', id: 'LIST' }, { type: 'Task', id: 'BOARD' }],
    }),
  }),
});

export const {
  useGetTasksQuery,
  useGetBoardTasksQuery,
  useGetMultiTaggedQuery,
  useCreateTaskMutation,
  useUpdateTaskMutation,
  useDeleteTaskMutation,
} = tasksApi;
