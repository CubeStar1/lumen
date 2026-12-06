import { Easing } from "remotion";

export const ink = "#101B2D";
export const muted = "#6F6A60";
export const paper = "#F3F0E8";
export const accent = "#1F63F0";
export const sans = "Inter";
export const serif = "Instrument Serif";
export const mono = "JetBrains Mono";

export const easeOut = Easing.bezier(0.16, 1, 0.3, 1);
export const easeInOut = Easing.bezier(0.65, 0, 0.35, 1);
export const clamp = { extrapolateLeft: "clamp", extrapolateRight: "clamp" } as const;
