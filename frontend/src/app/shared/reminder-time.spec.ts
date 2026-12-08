import { describe,it,expect } from 'vitest';
import { defaultSameDayTime,reminderError } from './reminder-time';
describe('Appointment reminder calendar times',()=>{
  it.each([['15:00','08:00'],['08:00','07:30'],['06:00','05:30'],['00:15','00:00']])('defaults before an appointment at %s',(start,expected)=>expect(defaultSameDayTime(start)).toBe(expected));
  it('accepts custom times on the appointment date and on previous dates',()=>{
    expect(reminderError('2026-12-08','15:00','08:00','2026-12-08T14:00')).toBe('');
    expect(reminderError('2026-12-08','15:00',null,'2026-12-07T20:00')).toBe('');
  });
  it('rejects reminders at or after the start and missing custom input',()=>{
    expect(reminderError('2026-12-08','15:00','16:00',null)).not.toBe('');
    expect(reminderError('2026-12-08','15:00',null,'2026-12-08T15:00')).not.toBe('');
    expect(reminderError('2026-12-08','15:00',null,'')).not.toBe('');
  });
  it('explains the previous-day choice for a midnight appointment',()=>expect(reminderError('2026-12-08','00:00','00:00',null)).toContain('önceki gün'));
});
