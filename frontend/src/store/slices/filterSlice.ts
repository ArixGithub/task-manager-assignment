import { createSlice, type PayloadAction } from '@reduxjs/toolkit';

export interface FilterState {
  page: number;
  pageSize: number;
  tagId?: number;
  priority?: number;
  status?: number;
}

const initialState: FilterState = {
  page: 1,
  pageSize: 10,
};

const filterSlice = createSlice({
  name: 'filter',
  initialState,
  reducers: {
    setTagId(state, action: PayloadAction<number | undefined>) {
      state.tagId = action.payload;
      state.page = 1;
    },
    setPriority(state, action: PayloadAction<number | undefined>) {
      state.priority = action.payload;
      state.page = 1;
    },
    setStatus(state, action: PayloadAction<number | undefined>) {
      state.status = action.payload;
      state.page = 1;
    },
    setPage(state, action: PayloadAction<number>) {
      state.page = action.payload;
    },
  },
});

export const { setTagId, setPriority, setStatus, setPage } = filterSlice.actions;
export default filterSlice.reducer;
