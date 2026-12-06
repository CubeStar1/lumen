import { Img, Interactive, interpolate, staticFile } from "remotion";
import { INK, DOOR, PHOTO, PlanOverlay } from "../components/PlanOverlay";
import { Reveal } from "../components/Reveal";
import { SectionLabel } from "../components/SectionLabel";
import { useTime } from "../components/useTime";
import { accent, clamp, easeInOut, easeOut } from "../theme";

const PLATE = { left: 160, top: 268, width: 880 };
const PLATE_H = (PLATE.width * PHOTO.height) / PHOTO.width;
const SCAN = { start: 18, end: 96 };

const ROWS = [
  { label: "Walls", value: 35, at: 60 },
  { label: "Rooms", value: 12, at: 104 },
  { label: "Doors", value: 9, at: 114 },
  { label: "Floor area", value: 93, unit: "m²", at: 128 },
  { label: "Footprint", text: "10.5 × 8.9 m", at: 138 },
];

const CornerMarks = () => (
  <>
    {[
      { left: -18, top: -18, borderLeft: true, borderTop: true },
      { right: -18, top: -18, borderRight: true, borderTop: true },
      { left: -18, bottom: -18, borderLeft: true, borderBottom: true },
      { right: -18, bottom: -18, borderRight: true, borderBottom: true },
    ].map(({ borderLeft, borderTop, borderRight, borderBottom, ...pos }, i) => (
      <div
        key={i}
        style={{
          position: "absolute",
          width: 22,
          height: 22,
          ...pos,
          borderLeft: borderLeft ? "1.5px solid rgba(16,27,45,0.35)" : undefined,
          borderTop: borderTop ? "1.5px solid rgba(16,27,45,0.35)" : undefined,
          borderRight: borderRight ? "1.5px solid rgba(16,27,45,0.35)" : undefined,
          borderBottom: borderBottom ? "1.5px solid rgba(16,27,45,0.35)" : undefined,
        }}
      />
    ))}
  </>
);

const Row = ({ label, value, unit, text, at }: { readonly label: string; readonly value?: number; readonly unit?: string; readonly text?: string; readonly at: number }) => {
  const time = useTime();
  const p = interpolate(time, [at, at + 24], [0, 1], { ...clamp, easing: easeOut });
  return (
    <div
      style={{
        display: "flex",
        alignItems: "baseline",
        justifyContent: "space-between",
        padding: "20px 0 18px",
        borderTop: "1px solid rgba(16,27,45,0.14)",
        opacity: interpolate(time, [at, at + 10], [0, 1], clamp),
        translate: `${interpolate(time, [at, at + 20], [16, 0], { ...clamp, easing: easeOut })}px 0`,
      }}
    >
      <span style={{ fontFamily: "Inter", fontSize: 26, color: "#6F6A60" }}>{label}</span>
      <span style={{ fontFamily: "Instrument Serif", fontSize: 64, lineHeight: 1, color: INK }}>
        {text ?? Math.round((value ?? 0) * p)}
        {unit ? <span style={{ fontSize: 36, marginLeft: 8 }}>{unit}</span> : null}
      </span>
    </div>
  );
};

const LegendItem = ({ color, height, label }: { readonly color: string; readonly height: number; readonly label: string }) => (
  <div style={{ display: "flex", alignItems: "center", gap: 12 }}>
    <span style={{ width: 30, height, backgroundColor: color, borderRadius: 1 }} />
    <span style={{ fontFamily: "Inter", fontSize: 21, color: "#6F6A60" }}>{label}</span>
  </div>
);

const ReadInner = () => {
  const time = useTime();
  const scanY = interpolate(time, [SCAN.start, SCAN.end], [0, 100], { ...clamp, easing: easeInOut });
  return (
    <>
      <div style={{ position: "absolute", left: PLATE.left, top: 84, width: 1600 }}>
        <SectionLabel index="02" label="Plan recognition" />
        <Reveal
          text="From a photograph to a structured, metric plan."
          delay={6}
          stagger={2}
          style={{ marginTop: 18, fontFamily: "Instrument Serif", fontSize: 76, color: INK, lineHeight: 1.05 }}
        />
      </div>

      <div
        style={{
          position: "absolute",
          ...PLATE,
          height: PLATE_H,
          opacity: interpolate(time, [0, 16], [0, 1], clamp),
          translate: `0 ${interpolate(time, [0, 24], [24, 0], { ...clamp, easing: easeOut })}px`,
        }}
      >
        <CornerMarks />
        <div
          style={{
            position: "absolute",
            inset: 0,
            overflow: "hidden",
            borderRadius: 4,
            backgroundColor: "#FFFFFF",
            boxShadow: "0 0 0 1px rgba(16,27,45,0.1), 0 40px 80px -40px rgba(16,27,45,0.3)",
          }}
        >
          <Img
            src={staticFile("plans/indian_30x35_input.jpg")}
            style={{ position: "absolute", inset: 0, width: "100%", height: "100%", opacity: interpolate(time, [SCAN.end, SCAN.end + 30], [1, 0.16], clamp) }}
          />
          <PlanOverlay time={time} scanStart={SCAN.start} scanEnd={SCAN.end} />
          <div style={{ position: "absolute", inset: 0, opacity: interpolate(time, [SCAN.start - 4, SCAN.start + 4, SCAN.end - 4, SCAN.end + 6], [0, 1, 1, 0], clamp) }}>
            <div style={{ position: "absolute", left: 0, right: 0, top: `calc(${scanY}% - 90px)`, height: 90, background: "linear-gradient(to bottom, rgba(31,99,240,0), rgba(31,99,240,0.10))" }} />
            <div style={{ position: "absolute", left: 0, right: 0, top: `${scanY}%`, height: 1.5, backgroundColor: accent, boxShadow: "0 0 12px rgba(31,99,240,0.6)" }} />
          </div>
        </div>
        <div
          style={{
            position: "absolute",
            left: 0,
            top: PLATE_H + 30,
            fontFamily: "Instrument Serif",
            fontStyle: "italic",
            fontSize: 26,
            color: "#6F6A60",
            opacity: interpolate(time, [SCAN.end + 10, SCAN.end + 26], [0, 1], clamp),
          }}
        >
          Fig. 1 — Photograph of a 30 × 35 ft plan, with the extracted geometry registered on top.
        </div>
      </div>

      <div style={{ position: "absolute", left: 1140, top: 290, width: 620 }}>
        <div
          style={{
            fontFamily: "Inter",
            fontSize: 22,
            fontWeight: 600,
            letterSpacing: "0.16em",
            color: "#8C867A",
            marginBottom: 14,
            opacity: interpolate(time, [50, 62], [0, 1], clamp),
          }}
        >
          EXTRACTED
        </div>
        {ROWS.map((row) => (
          <Row key={row.label} {...row} />
        ))}
        <div
          style={{
            display: "flex",
            gap: 34,
            paddingTop: 26,
            borderTop: "1px solid rgba(16,27,45,0.14)",
            opacity: interpolate(time, [150, 166], [0, 1], clamp),
          }}
        >
          <LegendItem color={INK} height={8} label="Exterior wall" />
          <LegendItem color={INK} height={4} label="Interior wall" />
          <LegendItem color={DOOR} height={5} label="Door" />
        </div>
      </div>
    </>
  );
};

export const Read = Interactive.create({ Component: ReadInner, layout: "absolute-fill" });
