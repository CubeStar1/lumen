import type { CSSProperties, ReactNode } from "react";

/** Landscape iPad frame. The screen takes the given aspect ratio so the recording is never cropped. */
export const Ipad = ({
  width,
  screenAspect,
  children,
  style,
}: {
  readonly width: number;
  readonly screenAspect: number;
  readonly children: ReactNode;
  readonly style?: CSSProperties;
}) => {
  const bezel = width * 0.021;
  const screenRadius = width * 0.017;
  const screenWidth = width - 2 * bezel;
  return (
    <div
      style={{
        position: "relative",
        width,
        height: screenWidth / screenAspect + 2 * bezel,
        padding: bezel,
        borderRadius: screenRadius + bezel,
        backgroundColor: "#121316",
        boxShadow: [
          "inset 0 0 0 1px rgba(255,255,255,0.10)",
          "0 0 0 1.5px #8A8E96",
          "0 0 0 3px #C9CCD2",
          "0 50px 100px -30px rgba(16,27,45,0.40)",
          "0 20px 40px -20px rgba(16,27,45,0.30)",
        ].join(", "),
        ...style,
      }}
    >
      <div
        style={{
          position: "absolute",
          top: bezel / 2 - 3,
          left: "50%",
          width: 6,
          height: 6,
          marginLeft: -3,
          borderRadius: 3,
          backgroundColor: "#24262B",
          boxShadow: "inset 0 0 0 1px rgba(255,255,255,0.08)",
        }}
      />
      <div style={{ position: "relative", width: "100%", height: "100%", borderRadius: screenRadius, overflow: "hidden", backgroundColor: "#000" }}>
        {children}
      </div>
    </div>
  );
};
