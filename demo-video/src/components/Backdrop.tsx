import { AbsoluteFill, interpolate, useCurrentFrame, useVideoConfig } from "remotion";

export const Backdrop = () => {
  const frame = useCurrentFrame();
  const { durationInFrames } = useVideoConfig();
  const drift = interpolate(frame, [0, durationInFrames], [0, 96]);
  return (
    <AbsoluteFill style={{ backgroundColor: "#F3F0E8" }}>
      <AbsoluteFill
        style={{
          backgroundImage:
            "linear-gradient(rgba(16,27,45,0.055) 1px, transparent 1px), linear-gradient(90deg, rgba(16,27,45,0.055) 1px, transparent 1px)",
          backgroundSize: "48px 48px",
          backgroundPosition: `${drift}px ${drift / 2}px`,
          maskImage: "radial-gradient(ellipse 75% 70% at 50% 50%, black 30%, transparent 100%)",
        }}
      />
      <AbsoluteFill
        style={{
          background:
            "radial-gradient(ellipse 60% 50% at 70% 40%, rgba(31,99,240,0.07), transparent 70%), radial-gradient(ellipse 50% 60% at 15% 90%, rgba(214,170,110,0.10), transparent 70%)",
        }}
      />
    </AbsoluteFill>
  );
};
