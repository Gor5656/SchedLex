interface MessageBannerProps {
  variant: 'success' | 'error' | 'info';
  message: string;
}

export function MessageBanner({ variant, message }: MessageBannerProps) {
  return <div className={`message-banner ${variant}`}>{message}</div>;
}
