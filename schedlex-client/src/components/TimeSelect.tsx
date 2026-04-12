import { useEffect, useState } from 'react';

const hourOptions = Array.from({ length: 24 }, (_, index) => index.toString().padStart(2, '0'));
const minuteOptions = ['00', '15', '30', '45'];

interface TimeSelectProps {
  id?: string;
  value: string;
  onChange: (value: string) => void;
  required?: boolean;
  minTime?: string;
  maxTime?: string;
}

export function TimeSelect({ id, value, onChange, required, minTime, maxTime }: TimeSelectProps) {
  const [hour, setHour] = useState('');
  const [minute, setMinute] = useState('');

  const minMinutes = toMinutes(minTime);
  const maxMinutes = toMinutes(maxTime);
  const availableHours = hourOptions.filter((option) => {
    const hourMinutes = Number(option) * 60;
    return (minMinutes === null || hourMinutes + 45 >= minMinutes) && (maxMinutes === null || hourMinutes <= maxMinutes);
  });
  const availableMinutes = minuteOptions.filter((option) => {
    if (!hour) {
      return true;
    }

    const totalMinutes = Number(hour) * 60 + Number(option);
    return (minMinutes === null || totalMinutes >= minMinutes) && (maxMinutes === null || totalMinutes <= maxMinutes);
  });

  useEffect(() => {
    const [nextHour = '', nextMinute = ''] = value.split(':');
    setHour(nextHour);
    setMinute(nextMinute);
  }, [value]);

  const updateHour = (nextHour: string) => {
    setHour(nextHour);
    onChange(nextHour && minute ? `${nextHour}:${minute}` : '');
  };

  const updateMinute = (nextMinute: string) => {
    setMinute(nextMinute);
    onChange(hour && nextMinute ? `${hour}:${nextMinute}` : '');
  };

  return (
    <div className="time-select-group">
      <select id={id} value={hour} onChange={(event) => updateHour(event.target.value)} required={required}>
        <option value="">HH</option>
        {availableHours.map((option) => (
          <option key={option} value={option}>
            {option}
          </option>
        ))}
      </select>
      <span>:</span>
      <select value={minute} onChange={(event) => updateMinute(event.target.value)} required={required}>
        <option value="">MM</option>
        {availableMinutes.map((option) => (
          <option key={option} value={option}>
            {option}
          </option>
        ))}
      </select>
    </div>
  );
}

function toMinutes(value?: string) {
  if (!value) {
    return null;
  }

  const [hour, minute] = value.split(':').map(Number);
  return Number.isNaN(hour) || Number.isNaN(minute) ? null : hour * 60 + minute;
}
