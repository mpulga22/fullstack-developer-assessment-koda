interface BadgeProps {
  value: string;
}

const toModifier = (value: string) => value.toLowerCase().replace(/\s+/g, '-');

export function Badge({ value }: BadgeProps) {
  return <span className={`badge badge--${toModifier(value)}`}>{value}</span>;
}
