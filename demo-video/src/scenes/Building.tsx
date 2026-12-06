import { Img, Interactive, interpolate, staticFile} from "remotion";
import { useTime } from "../components/useTime";
import { Reveal } from "../components/Reveal";
import { SectionLabel } from "../components/SectionLabel";
import { Sequence3D } from "../components/Sequence3D";
import { clamp, easeOut, mono } from "../theme";

const SHEET_WIDTH = 560;
const SCALE = SHEET_WIDTH / 980;
const FLOORS = [
  { name: "Ground", box: [35, 20, 280, 400] },
  { name: "First", box: [300, 20, 555, 400] },
  { name: "Terrace", box: [630, 20, 880, 400] },
];
const DROP = 24;

const FloorBox = ({ name, box, delay }: { readonly name: string; readonly box: number[]; readonly delay: number }) => {
  const frame = useTime();
  const [x0, y0, x1, y1] = box.map((v) => v * SCALE);
  const p = interpolate(frame, [delay, delay + 16], [0, 1], { ...clamp, easing: easeOut });
  return (
    <div
      style={{
        position: "absolute",
        left: x0,
        top: y0,
        width: x1 - x0,
        height: y1 - y0,
        border: "2.5px solid #1F63F0",
        borderRadius: 6,
        backgroundColor: "rgba(31,99,240,0.07)",
        opacity: p,
        scale: interpolate(p, [0, 1], [1.08, 1]),
      }}
    >
      <div
        style={{
          position: "absolute",
          top: -34,
          left: -2,
          padding: "4px 10px",
          borderRadius: 6,
          backgroundColor: "#1F63F0",
          color: "white",
          fontFamily: mono,
          fontSize: 16,
          letterSpacing: "0.08em",
        }}
      >
        {name.toUpperCase()}
      </div>
    </div>
  );
};

const BuildingInner = () => {
  const frame = useTime();
  return (
    <>
      <Sequence3D folder="stack" files={360} delay={DROP} style={{ left: 760, top: 60, width: 1280, height: 960, opacity: interpolate(frame, [DROP, DROP + 6], [0, 1], clamp) }} />
      <div style={{ position: "absolute", left: 140, top: 130, width: 640 }}>
        <SectionLabel index="05" label="Multi-storey buildings" />
        <Reveal
          text="A whole building from one drawing sheet."
          delay={6}
          stagger={3}
          style={{ marginTop: 22, fontFamily: "Instrument Serif", fontSize: 80, color: "#101B2D", lineHeight: 1.0 }}
        />
      </div>
      <div
        style={{
          position: "absolute",
          left: 140,
          top: 520,
          padding: 20,
          paddingTop: 50,
          borderRadius: 20,
          backgroundColor: "#FDFCF9",
          boxShadow: "0 1px 0 rgba(16,27,45,0.06), 0 40px 80px -40px rgba(16,27,45,0.35)",
          opacity: interpolate(frame, [4, 20], [0, 1], clamp),
          translate: `0 ${interpolate(frame, [4, 30], [30, 0], { ...clamp, easing: easeOut })}px`,
        }}
      >
        <div style={{ position: "relative", width: SHEET_WIDTH, height: 425 * SCALE }}>
          <Img src={staticFile("plans/building_input.jpg")} style={{ width: SHEET_WIDTH, height: 425 * SCALE }} />
          {FLOORS.map((floor, i) => (
            <FloorBox key={floor.name} name={floor.name} box={floor.box} delay={DROP + i * 18} />
          ))}
        </div>
      </div>
      <div
        style={{
          position: "absolute",
          left: 140,
          top: 870,
          width: 600,
          fontFamily: "Inter",
          fontSize: 28,
          lineHeight: 1.4,
          color: "#5D584F",
          opacity: interpolate(frame, [90, 106], [0, 1], clamp),
        }}
      >
        Each plan is located on the sheet, read separately and aligned to the floor below. Result: 3 levels, 24 rooms, one curved staircase.
      </div>
    </>
  );
};

export const Building = Interactive.create({ Component: BuildingInner, layout: "absolute-fill" });
