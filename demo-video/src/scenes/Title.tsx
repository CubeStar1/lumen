import { Interactive, interpolate} from "remotion";
import { useTime } from "../components/useTime";
import { Reveal } from "../components/Reveal";
import { accent, clamp, easeOut } from "../theme";

const TitleInner = () => {
  const frame = useTime();
  return (
    <div style={{ display: "flex", flexDirection: "column", alignItems: "center" }}>
      <Reveal text="Lumen" delay={4} style={{ fontFamily: "Instrument Serif", fontSize: 260, lineHeight: 1, color: "#101B2D", justifyContent: "center" }} />
      <div style={{ marginTop: 10, height: 3, borderRadius: 2, backgroundColor: accent, width: interpolate(frame, [18, 48], [0, 200], { ...clamp, easing: easeOut }) }} />
      <Interactive.Div
        name="Subtitle"
        style={{
          marginTop: 36,
          fontFamily: "Inter",
          fontSize: 44,
          color: "#3E3A33",
          opacity: interpolate(frame, [24, 42], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }),
        }}
      >
        An augmented reality floor plan visualizer
      </Interactive.Div>
    </div>
  );
};

export const Title = Interactive.create({ Component: TitleInner, layout: "absolute-fill" });
