import { useState, useEffect } from 'react';
import {
  Box, TextField, MenuItem, Select, FormControl, InputLabel,
  Autocomplete, Button, Stack, CircularProgress, Typography, Divider,
} from '@mui/material';
import { DateTimePicker } from '@mui/x-date-pickers';
import { renderMultiSectionDigitalClockTimeView } from '@mui/x-date-pickers/timeViewRenderers';
import { useForm, Controller, type Resolver } from 'react-hook-form';
import { yupResolver } from '@hookform/resolvers/yup';
import * as yup from 'yup';
import type { ValidationError } from 'yup';
import dayjs, { type Dayjs } from 'dayjs';
import { useGetTagsQuery } from '../store/api/tagsApi';
import { useGetUsersQuery, useCreateUserMutation } from '../store/api/usersApi';
import type { Task, Tag, User } from '../types';
import { TaskPriority, TaskStatus } from '../types';
import { PRIORITY_LABELS, STATUS_LABELS } from '../utils/taskUtils';

interface FormValues {
  title: string;
  description: string;
  dueDate: Dayjs | null;
  priority: TaskPriority;
  status: TaskStatus;
  userId: number;
  tagIds: number[];
}

const schema = yup.object({
  title: yup.string().required('Title is required').max(200),
  description: yup.string().required('Description is required').max(2000),
  dueDate: yup.mixed<Dayjs>().required('Due date is required').nullable(),
  priority: yup.number().required(),
  status: yup.number().required(),
  userId: yup.number().required('User is required').min(1, 'User is required'),
  tagIds: yup.array().of(yup.number().required()).default([]),
});

export interface TaskSaveData {
  title: string;
  description: string;
  dueDate: string;
  priority: TaskPriority;
  status: TaskStatus;
  userId: number;
  tagIds: number[];
}

interface Props {
  task?: Task;
  onSave: (data: TaskSaveData) => Promise<void>;
  onCancel: () => void;
  onDirtyChange?: (dirty: boolean) => void;
}

const userSchema = yup.object({
  fullName: yup.string().required('Full name is required').max(200),
  telephone: yup.string().required('Telephone is required')
    .matches(/^\+?[0-9\s\-()]{7,20}$/, 'Invalid telephone format'),
  email: yup.string().required('Email is required').email('Invalid email'),
});

export default function TaskForm({ task, onSave, onCancel, onDirtyChange }: Props) {
  const { data: tags = [] } = useGetTagsQuery();
  const { data: users = [] } = useGetUsersQuery();
  const [createUser] = useCreateUserMutation();
  const [showNewUser, setShowNewUser] = useState(false);
  const [newUserData, setNewUserData] = useState({ fullName: '', telephone: '', email: '' });
  const [newUserErrors, setNewUserErrors] = useState<Record<string, string>>({});
  const [saving, setSaving] = useState(false);

  const { control, handleSubmit, formState: { errors, isDirty }, watch } = useForm<FormValues>({
    resolver: yupResolver(schema) as unknown as Resolver<FormValues>,
    defaultValues: {
      title: task?.title ?? '',
      description: task?.description ?? '',
      dueDate: task ? dayjs(task.dueDate.endsWith('Z') ? task.dueDate : task.dueDate + 'Z') : null,
      priority: task?.priority ?? TaskPriority.Medium,
      status: task?.status ?? TaskStatus.Pending,
      userId: task?.userId ?? 0,
      tagIds: task?.tags.map((t) => t.id) ?? [],
    },
  });

  const isEdit = !!task;

  useEffect(() => {
    onDirtyChange?.(isDirty);
  }, [isDirty, onDirtyChange]);

  const dueDateValue = watch('dueDate');
  const isPastDue = dueDateValue && dayjs(dueDateValue).isBefore(dayjs());

  const onSubmit = async (values: FormValues) => {
    if (!values.dueDate) return;
    setSaving(true);
    try {
      await onSave({
        title: values.title,
        description: values.description,
        dueDate: values.dueDate.toISOString(),
        priority: values.priority,
        status: values.status,
        userId: values.userId,
        tagIds: values.tagIds,
      });
    } finally {
      setSaving(false);
    }
  };

  const handleCreateUser = async () => {
    try {
      await userSchema.validate(newUserData, { abortEarly: false });
    } catch (err) {
      const errs: Record<string, string> = {};
      (err as ValidationError).inner?.forEach((e) => { if (e.path) errs[e.path] = e.message; });
      setNewUserErrors(errs);
      return;
    }
    setNewUserErrors({});
    try {
      await createUser(newUserData).unwrap();
      setShowNewUser(false);
      setNewUserData({ fullName: '', telephone: '', email: '' });
    } catch {
      // handled via toast in parent
    }
  };

  return (
    <Box component="form" onSubmit={handleSubmit(onSubmit)} sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 2 }}>
      <Controller name="title" control={control} render={({ field }) => (
        <TextField {...field} label="Title" error={!!errors.title} helperText={errors.title?.message} fullWidth />
      )} />

      <Controller name="description" control={control} render={({ field }) => (
        <TextField {...field} label="Description" multiline rows={3} error={!!errors.description} helperText={errors.description?.message} fullWidth />
      )} />

      <Controller name="dueDate" control={control} render={({ field }) => (
        <Box>
          <DateTimePicker
            label="Due Date"
            value={field.value}
            onChange={field.onChange}
            ampm={false}
            viewRenderers={{
              hours: renderMultiSectionDigitalClockTimeView,
              minutes: renderMultiSectionDigitalClockTimeView,
              meridiem: renderMultiSectionDigitalClockTimeView,
            }}
            slotProps={{
              textField: {
                error: !!errors.dueDate || (!isEdit && !!isPastDue),
                helperText: errors.dueDate?.message ?? (isEdit && isPastDue ? 'Warning: due date is in the past' : undefined),
                fullWidth: true,
              },
            }}
          />
        </Box>
      )} />

      <Controller name="priority" control={control} render={({ field }) => (
        <FormControl fullWidth>
          <InputLabel>Priority</InputLabel>
          <Select {...field} label="Priority">
            {Object.entries(PRIORITY_LABELS).map(([val, label]) => (
              <MenuItem key={val} value={Number(val)}>{label}</MenuItem>
            ))}
          </Select>
        </FormControl>
      )} />

      <Controller name="status" control={control} render={({ field }) => (
        <FormControl fullWidth>
          <InputLabel>Status</InputLabel>
          <Select {...field} label="Status">
            {Object.entries(STATUS_LABELS).map(([val, label]) => (
              <MenuItem key={val} value={Number(val)}>{label}</MenuItem>
            ))}
          </Select>
        </FormControl>
      )} />

      <Controller name="tagIds" control={control} render={({ field }) => (
        <Autocomplete
          multiple
          options={tags}
          getOptionLabel={(o: Tag) => o.name}
          value={tags.filter((t) => field.value.includes(t.id))}
          onChange={(_, selected) => field.onChange(selected.map((s) => s.id))}
          renderInput={(params) => <TextField {...params} label="Tags" />}
        />
      )} />

      <Controller name="userId" control={control} render={({ field }) => (
        <FormControl fullWidth error={!!errors.userId}>
          <Autocomplete
            options={users}
            getOptionLabel={(u: User) => u.fullName}
            value={users.find((u) => u.id === field.value) ?? null}
            onChange={(_, selected) => field.onChange(selected?.id ?? 0)}
            renderInput={(params) => (
              <TextField {...params} label="User" error={!!errors.userId} helperText={errors.userId?.message} />
            )}
          />
          <Box sx={{ mt: 1 }}>
            <Button size="small" onClick={() => setShowNewUser((v) => !v)}>
              {showNewUser ? 'Cancel new user' : '+ Create new user'}
            </Button>
          </Box>
        </FormControl>
      )} />

      {showNewUser && (
        <Box sx={{ border: '1px solid #ccc', borderRadius: 1, p: 2 }}>
          <Typography variant="subtitle2" sx={{ mb: 1 }}>New User</Typography>
          <Stack spacing={1}>
            <TextField
              label="Full Name" size="small" value={newUserData.fullName}
              onChange={(e) => setNewUserData((d) => ({ ...d, fullName: e.target.value }))}
              error={!!newUserErrors.fullName} helperText={newUserErrors.fullName}
            />
            <TextField
              label="Telephone" size="small" value={newUserData.telephone}
              onChange={(e) => setNewUserData((d) => ({ ...d, telephone: e.target.value }))}
              error={!!newUserErrors.telephone} helperText={newUserErrors.telephone}
            />
            <TextField
              label="Email" size="small" value={newUserData.email}
              onChange={(e) => setNewUserData((d) => ({ ...d, email: e.target.value }))}
              error={!!newUserErrors.email} helperText={newUserErrors.email}
            />
            <Button variant="outlined" size="small" onClick={handleCreateUser}>Save User</Button>
          </Stack>
        </Box>
      )}

      <Divider />

      <Stack direction="row" spacing={1} justifyContent="flex-end">
        <Button onClick={onCancel} disabled={saving}>Cancel</Button>
        <Button type="submit" variant="contained" disabled={saving}>
          {saving ? <CircularProgress size={20} /> : isEdit ? 'Update' : 'Create'}
        </Button>
      </Stack>
    </Box>
  );
}
