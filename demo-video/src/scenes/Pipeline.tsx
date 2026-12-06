import { Interactive, interpolate} from "remotion";
import { useTime } from "../components/useTime";
import { Logo } from "../components/Logo";
import { Reveal } from "../components/Reveal";
import { SectionLabel } from "../components/SectionLabel";
import type { LogoName } from "../data/logos";
import { accent, clamp, easeOut } from "../theme";

type Stage = { readonly title: string; readonly body: string; readonly logo: LogoName };

const STAGES: readonly Stage[] = [
  { title: "Extraction", body: "The vision model returns walls, openings, room labels, stairs and printed dimensions, in pixels.", logo: "openai" },
  { title: "Scale", body: "Pixels per metre from the dimension strings, with door widths as a fallback.", logo: "python" },
  { title: "Normalisation", body: "Walls are snapped to the plan's dominant directions so that corners meet exactly.", logo: "numpy" },
  { title: "Wall graph", body: "Walls form a planar graph; each room is the face around its label point.", logo: "numpy" },
  { title: "Validation", body: "Errors are returned to the model with feedback for one retry.", logo: "pydantic" },
  { title: "World frame", body: "Levels share one frame; stairs become steps, landings and railings.", logo: "python" },
  { title: "3D build", body: "Unity extrudes walls, cuts openings and triangulates floors on device.", logo: "unity" },
];
const W = 390;
const H = 250;
const GAP_X = 36;
const GAP_Y = 40;
const LEFT = (1920 - 4 * W - 3 * GAP_X) / 2;
const TOP = 330;

const StageCard = ({ stage, index }: { readonly stage: Stage; readonly index: number }) => {
  const frame = useTime();
  const row = index < 4 ? 0 : 1;
  const col = row === 0 ? index : index - 4;
  const offset = row === 1 ? (W + GAP_X) / 2 : 0;
  const delay = 22 + index * 12;
  return (
    <div
      style={{
        position: "absolute",
        left: LEFT + offset + col * (W + GAP_X),
        top: TOP + row * (H + GAP_Y),
        width: W,
        height: H,
        padding: "28px 30px",
        borderRadius: 22,
        backgroundColor: "#FDFCF9",
        boxShadow: "0 1px 0 rgba(16,27,45,0.06), 0 30px 60px -34px rgba(16,27,45,0.3)",
        opacity: interpolate(frame, [delay, delay + 12], [0, 1], clamp),
        translate: `0 ${interpolate(frame, [delay, delay + 24], [36, 0], { ...clamp, easing: easeOut })}px`,
      }}
    >
      <div style={{ display: "flex", alignItems: "center", gap: 16 }}>
        <div
          style={{
            width: 46,
            height: 46,
            borderRadius: 23,
            backgroundColor: accent,
            color: "white",
            display: "flex",
            alignItems: "center",
            justifyContent: "center",
            fontFamily: "Inter",
            fontWeight: 600,
            fontSize: 22,
          }}
        >
          {index + 1}
        </div>
        <div style={{ fontFamily: "Inter", fontSize: 29, fontWeight: 600, color: "#101B2D", flex: 1 }}>{stage.title}</div>
        <Logo name={stage.logo} size={30} />
      </div>
      <div style={{ marginTop: 18, fontFamily: "Inter", fontSize: 23, lineHeight: 1.42, color: "#5D584F" }}>{stage.body}</div>
    </div>
  );
};

const PipelineInner = () => (
  <>
    <div style={{ position: "absolute", left: LEFT, top: 96, width: 1600 }}>
      <SectionLabel index="07" label="Reconstruction pipeline" />
      <Reveal
        text="Seven stages from pixels to a 3D building."
        delay={6}
        stagger={2}
        style={{ marginTop: 20, fontFamily: "Instrument Serif", fontSize: 76, color: "#101B2D", lineHeight: 1.05 }}
      />
    </div>
    {STAGES.map((stage, i) => (
      <StageCard key={stage.title} stage={stage} index={i} />
    ))}
  </>
);

export const Pipeline = Interactive.create({ Component: PipelineInner, layout: "absolute-fill" });
