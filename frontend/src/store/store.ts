import { configureStore } from '@reduxjs/toolkit';
import { tasksApi } from './api/tasksApi';
import { usersApi } from './api/usersApi';
import { tagsApi } from './api/tagsApi';
import filterReducer from './slices/filterSlice';

export const store = configureStore({
  reducer: {
    [tasksApi.reducerPath]: tasksApi.reducer,
    [usersApi.reducerPath]: usersApi.reducer,
    [tagsApi.reducerPath]: tagsApi.reducer,
    filter: filterReducer,
  },
  middleware: (getDefaultMiddleware) =>
    getDefaultMiddleware()
      .concat(tasksApi.middleware)
      .concat(usersApi.middleware)
      .concat(tagsApi.middleware),
});

export type RootState = ReturnType<typeof store.getState>;
export type AppDispatch = typeof store.dispatch;
