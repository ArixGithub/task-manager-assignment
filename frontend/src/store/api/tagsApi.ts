import { createApi, fetchBaseQuery } from '@reduxjs/toolkit/query/react';
import type { Tag } from '../../types';

export const tagsApi = createApi({
  reducerPath: 'tagsApi',
  baseQuery: fetchBaseQuery({ baseUrl: 'http://localhost:5290/api' }),
  endpoints: (builder) => ({
    getTags: builder.query<Tag[], void>({
      query: () => '/tags',
    }),
  }),
});

export const { useGetTagsQuery } = tagsApi;
