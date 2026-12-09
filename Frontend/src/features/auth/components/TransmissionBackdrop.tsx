import "./TransmissionBackdrop.css";

const conductors = [
    "M0 220 Q54 241 116 211 C445 341 995 341 1324 211 Q1386 241 1440 220",
    "M0 300 Q60 325 127 292 C451 424 989 424 1313 292 Q1380 325 1440 300",
    "M0 384 Q65 402 140 374 C460 504 980 504 1300 374 Q1375 402 1440 384",
];

function TransmissionTower({ mirrored = false }: { mirrored?: boolean }) {
    return (
        <g className="transmission-backdrop__tower" transform={mirrored ? "translate(1440 0) scale(-1 1)" : undefined}>
            <path className="transmission-backdrop__tower-fill" d="M224 110 254 191 243 415 275 560 310 696H138l35-136 32-145-11-224Z" />
            <path className="transmission-backdrop__frame" d="
                M138 696 173 560 195 475 205 415 194 191 224 110 254 191 243 415 253 475 275 560 310 696
                M116 190H332L254 159H194ZM127 271H321L250 243H198ZM140 353H308L246 324H202Z
                M194 191H254M200 271H248M203 353H245M205 415H243M195 475H253M173 560H275M156 628H292M138 696H310
                M116 190v21m216-21v21M127 271v21m194-21v21M140 353v21m168-21v21
                M130 696h22m144 0h22" />
            <path className="transmission-backdrop__bracing" d="
                M207 156l47 35m-13-35-47 35M194 191l54 80m6-80-54 80m0 0 45 82m3-82-45 82m0 0 40 62m2-62-40 62
                m0 0 48 60m-10-60-48 60m0 0 80 85m-22-85-80 85m0 0 119 68m-17-68-119 68m0 0 154 68m-18-68-154 68
                M144 190l50-31v31l30-31 30 31v-31l50 31m-151 81 45-28 26 28 26-28 45 28m-132 82 39-29 22 29 22-29 39 29" />
            <path className="transmission-backdrop__insulators" d="
                M112 197h8m-8 5h8m-8 5h8m208-10h8m-8 5h8m-8 5h8
                M123 278h8m-8 5h8m-8 5h8m186-10h8m-8 5h8m-8 5h8
                M136 360h8m-8 5h8m-8 5h8m160-10h8m-8 5h8m-8 5h8" />
        </g>
    );
}

export default function TransmissionBackdrop() {
    return (
        <div className="transmission-backdrop" aria-hidden="true">
            <svg viewBox="0 0 1440 760" preserveAspectRatio="xMidYMax meet" focusable="false">
                <path className="transmission-backdrop__terrain" d="M0 688Q153 674 304 695T621 704Q789 696 940 704T1198 690Q1320 673 1440 695V760H0Z" />
                <path className="transmission-backdrop__shield" d="M0 115Q112 153 224 110C519 224 921 224 1216 110Q1328 153 1440 115" />
                {conductors.map((path) => (
                    <g key={path} className="transmission-backdrop__conductor">
                        <path className="transmission-backdrop__wire" d={path} />
                        <path className="transmission-backdrop__pulse" d={path} pathLength="100" />
                    </g>
                ))}
                <TransmissionTower />
                <TransmissionTower mirrored />
            </svg>
        </div>
    );
}
