import { Box, FormControl, InputLabel, MenuItem, Paper, Select, Typography } from '@mui/material';
import { useDispatch, useSelector } from 'react-redux';
import type { RootState } from '../../store/store';
import { setTagId, setPriority, setStatus } from '../../store/slices/filterSlice';
import { useGetTagsQuery } from '../../store/api/tagsApi';
import { PRIORITY_LABELS, STATUS_LABELS } from '../../utils/taskUtils';

export default function TasksFilterBar() {
  const dispatch = useDispatch();
  const filter = useSelector((s: RootState) => s.filter);
  const { data: tags = [] } = useGetTagsQuery();

  return (
    <Paper variant="outlined" sx={{ p: 2, mb: 2, backgroundColor: '#f5f5f5' }}>
      <Typography variant="subtitle2" sx={{ mb: 1, color: 'text.secondary', fontWeight: 600 }}>
        Filters
      </Typography>
      <Box sx={{ display: 'flex', gap: 2, flexWrap: 'wrap' }}>
        <FormControl size="small" sx={{ minWidth: 150, backgroundColor: 'white' }}>
          <InputLabel>Tag</InputLabel>
          <Select
            value={filter.tagId ?? ''}
            label="Tag"
            onChange={(e) =>
              dispatch(setTagId((e.target.value as string | number) === '' ? undefined : Number(e.target.value)))
            }
          >
            <MenuItem value="">All</MenuItem>
            {tags.map((t) => <MenuItem key={t.id} value={t.id}>{t.name}</MenuItem>)}
          </Select>
        </FormControl>

        <FormControl size="small" sx={{ minWidth: 140, backgroundColor: 'white' }}>
          <InputLabel>Priority</InputLabel>
          <Select
            value={filter.priority ?? ''}
            label="Priority"
            onChange={(e) =>
              dispatch(setPriority((e.target.value as string | number) === '' ? undefined : Number(e.target.value)))
            }
          >
            <MenuItem value="">All</MenuItem>
            {Object.entries(PRIORITY_LABELS).map(([val, label]) => (
              <MenuItem key={val} value={Number(val)}>{label}</MenuItem>
            ))}
          </Select>
        </FormControl>

        <FormControl size="small" sx={{ minWidth: 140, backgroundColor: 'white' }}>
          <InputLabel>Status</InputLabel>
          <Select
            value={filter.status ?? ''}
            label="Status"
            onChange={(e) =>
              dispatch(setStatus((e.target.value as string | number) === '' ? undefined : Number(e.target.value)))
            }
          >
            <MenuItem value="">All</MenuItem>
            {Object.entries(STATUS_LABELS).map(([val, label]) => (
              <MenuItem key={val} value={Number(val)}>{label}</MenuItem>
            ))}
          </Select>
        </FormControl>
      </Box>
    </Paper>
  );
}
