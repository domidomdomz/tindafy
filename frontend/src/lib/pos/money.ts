/** MidpointRounding.AwayFromZero to 2 decimal places (matches Domain/Pos). */
export function roundMoney(value: number): number {
  const sign = value < 0 ? -1 : 1;
  const abs = Math.abs(value);
  const scaled = abs * 100;
  const whole = Math.floor(scaled + 1e-9);
  const fraction = scaled - whole;
  const rounded = fraction >= 0.5 - 1e-9 ? whole + 1 : whole;
  return (sign * rounded) / 100;
}
