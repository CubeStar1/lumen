import { Img, Interactive, interpolate, staticFile} from "remotion";
import { useTime } from "../components/useTime";
import { Reveal } from "../components/Reveal";
import { clamp, easeOut } from "../theme";

const OutroInner = () => {
  const frame = useTime();
  return (
    <div style={{ display: "flex", flexDirection: "column", alignItems: "center" }}>
      <Img
        src={staticFile("seq/stack/359.webp")}
        style={{
          width: 820,
          height: 615,
          marginTop: -200,
          marginBottom: -110,
          opacity: interpolate(frame, [0, 20], [0, 1], clamp),
          translate: `0 ${interpolate(frame, [0, 40, 150], [30, 0, -10], { ...clamp, easing: easeOut })}px`,
        }}
      />
      <Reveal text="Lumen" delay={10} style={{ fontFamily: "Instrument Serif", fontSize: 170, lineHeight: 1, color: "#101B2D", justifyContent: "center" }} />
      <div style={{ marginTop: 22, fontFamily: "Inter", fontSize: 36, color: "#3E3A33", opacity: interpolate(frame, [26, 42], [0, 1], clamp) }}>
        An augmented reality floor plan visualizer
      </div>
      <div style={{ marginTop: 40, fontFamily: "Inter", fontSize: 30, fontWeight: 600, color: "#1F63F0", opacity: interpolate(frame, [48, 64], [0, 1], clamp) }}>
        Thank you
      </div>
    </div>
  );
};

export const Outro = Interactive.create({ Component: OutroInner, layout: "absolute-fill" });
