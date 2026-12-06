import { Interactive, interpolate} from "remotion";
import { useTime } from "../components/useTime";
import { Reveal } from "../components/Reveal";
import { SectionLabel } from "../components/SectionLabel";
import { accent, clamp, easeOut } from "../theme";

type Metric = { readonly label: string; readonly value: number; readonly baseline: number; readonly unit?: string; readonly lowerIsBetter?: boolean };

const METRICS: readonly Metric[] = [
  { label: "Wall F1", value: 0.99, baseline: 0.97 },
  { label: "Room IoU", value: 0.92, baseline: 0.89 },
  { label: "Opening recall", value: 0.99, baseline: 0.97 },
  { label: "Stair recall", value: 0.92, baseline: 0 },
  { label: "Opening position error", value: 0.03, baseline: 0.04, unit: "m", lowerIsBetter: true },
];
const W = 304;
const GAP = 26;
const LEFT = (1920 - 5 * W - 4 * GAP) / 2;

const Tile = ({ metric, index }: { readonly metric: Metric; readonly index: number }) => {
  const frame = useTime();
  const delay = 24 + index * 8;
  const p = interpolate(frame, [delay, delay + 40], [0, 1], { ...clamp, easing: easeOut });
  return (
    <div
      style={{
        position: "absolute",
        left: LEFT + index * (W + GAP),
        top: 400,
        width: W,
        height: 380,
        padding: "36px 32px",
        borderRadius: 22,
        backgroundColor: "#FDFCF9",
        boxShadow: "0 1px 0 rgba(16,27,45,0.06), 0 40px 80px -40px rgba(16,27,45,0.3)",
        display: "flex",
        flexDirection: "column",
        opacity: interpolate(frame, [delay - 6, delay + 8], [0, 1], clamp),
        translate: `0 ${interpolate(frame, [delay - 6, delay + 20], [40, 0], { ...clamp, easing: easeOut })}px`,
      }}
    >
      <div style={{ fontFamily: "Instrument Serif", fontSize: 118, lineHeight: 0.9, color: "#101B2D" }}>
        {(metric.value * p).toFixed(2)}
        {metric.unit ? <span style={{ fontSize: 56, marginLeft: 6 }}>{metric.unit}</span> : null}
      </div>
      <div style={{ marginTop: 18, fontFamily: "Inter", fontSize: 27, fontWeight: 600, lineHeight: 1.25, color: "#101B2D" }}>{metric.label}</div>
      <div style={{ marginTop: "auto", fontFamily: "Inter", fontSize: 21, color: "#8C867A", opacity: interpolate(frame, [delay + 30, delay + 44], [0, 1], clamp) }}>
        Baseline {metric.baseline.toFixed(2)}
        {metric.unit ? ` ${metric.unit}` : ""}
        <span style={{ color: accent, marginLeft: 10 }}>{metric.lowerIsBetter ? "▼" : "▲"}</span>
      </div>
    </div>
  );
};

const ResultsInner = () => {
  const frame = useTime();
  return (
    <>
      <div style={{ position: "absolute", left: LEFT, top: 110, width: 1600 }}>
        <SectionLabel index="08" label="Evaluation" />
        <Reveal
          text="Accuracy against hand-annotated ground truth."
          delay={6}
          stagger={2}
          style={{ marginTop: 20, fontFamily: "Instrument Serif", fontSize: 80, color: "#101B2D", lineHeight: 1.05 }}
        />
      </div>
      {METRICS.map((metric, i) => (
        <Tile key={metric.label} metric={metric} index={i} />
      ))}
      <div
        style={{
          position: "absolute",
          left: LEFT,
          top: 840,
          width: 1500,
          fontFamily: "Inter",
          fontSize: 24,
          lineHeight: 1.5,
          color: "#8C867A",
          opacity: interpolate(frame, [80, 96], [0, 1], clamp),
        }}
      >
        Mean over four test plans. Baseline is the first version of the pipeline. Estimated scale within 1% of ground truth.
      </div>
    </>
  );
};

export const Results = Interactive.create({ Component: ResultsInner, layout: "absolute-fill" });
