import { useCurrentFrame, useVideoConfig } from "remotion";

/** The current frame counted on a 30 fps clock. At 60 fps it advances in half steps, so animation timings stay in 30 fps units but render smoothly. */
export const useTime = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  return (frame * 30) / fps;
};
