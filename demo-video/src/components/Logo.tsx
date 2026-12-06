import { LOGOS, type LogoName } from "../data/logos";

export const Logo = ({ name, size }: { readonly name: LogoName; readonly size: number }) => (
  <svg width={size} height={size} viewBox="0 0 24 24" role="img" aria-label={LOGOS[name].title}>
    <path d={LOGOS[name].path} fill={LOGOS[name].hex} />
  </svg>
);
