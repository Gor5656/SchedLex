const uiLocale = 'en-GB';

function pad(value: number) {
  return value.toString().padStart(2, '0');
}

export function toApiLocalDateTime(value: string) {
  if (!value) {
    return value;
  }

  return value.length === 16 ? `${value}:00` : value;
}

export function toInputDateTime(value: string) {
  const date = new Date(value);

  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

export function splitDateTimeInput(value: string) {
  const input = toInputDateTime(value);

  return {
    date: input.slice(0, 10),
    time: input.slice(11, 16)
  };
}

export function combineDateAndTime(date: string, time: string) {
  if (!date || !time) {
    return '';
  }

  return `${date}T${time}`;
}

export function isQuarterHourTime(value: string) {
  if (!/^\d{2}:\d{2}$/.test(value)) {
    return false;
  }

  const [hours, minutes] = value.split(':').map(Number);
  return hours >= 0 && hours <= 23 && minutes >= 0 && minutes <= 59 && minutes % 15 === 0;
}

export function isTimeWithinRange(value: string, min: string, max: string) {
  if (!/^\d{2}:\d{2}$/.test(value)) {
    return false;
  }

  const toMinutes = (input: string) => {
    const [hours, minutes] = input.split(':').map(Number);
    return hours * 60 + minutes;
  };

  const total = toMinutes(value);
  return total >= toMinutes(min) && total <= toMinutes(max);
}

export function formatDateTime24(value: string) {
  return new Date(value).toLocaleString(uiLocale, {
    year: 'numeric',
    month: 'numeric',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false
  });
}

export function formatDate24(value: string) {
  return new Date(value).toLocaleDateString(uiLocale, {
    year: 'numeric',
    month: 'numeric',
    day: 'numeric'
  });
}

export function formatTime24(value: string) {
  return new Date(value).toLocaleTimeString(uiLocale, {
    hour: '2-digit',
    minute: '2-digit',
    hour12: false
  });
}

export function formatDateTimeRange24(start: string, end: string) {
  return `${formatDateTime24(start)} - ${formatTime24(end)}`;
}
