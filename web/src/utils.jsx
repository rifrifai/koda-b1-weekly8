/* eslint-disable react-hooks/set-state-in-effect */
/* eslint-disable react-refresh/only-export-components */
import { useEffect, useState } from "react";

export const rupiah = (n) => "Rp " + new Intl.NumberFormat("id-ID").format(n ?? 0);

const toDate = (iso) => new Date(/Z|[+-]\d\d:\d\d$/.test(iso) ? iso : iso + "Z");

export const dateTime = (iso) =>
toDate(iso).toLocaleString("id-ID", { day: "2-digit", month: "short", year: "numeric", hour: "2-digit", minute: "2-digit" });

export const dateOnly = (iso) =>
toDate(iso).toLocaleDateString("id-ID", { day: "numeric", month: "long", year: "numeric" });

export const initials = (name = "") =>
name.split(" ").filter(Boolean).slice(0, 2).map((w) => w[0].toUpperCase()).join("");

export const maskWallet = (number = "") => `KW •••• ${number.replace(/\D/g, "").slice(-4).padStart(4, "0")}`;

export const cx = (...parts) => parts.filter(Boolean).join(" ");

export const ui = {
    input: "block w-full rounded-xl border border-line bg-[#f1f5f4] px-3 py-2.5 text-ink focus:bg-white focus:outline-2 focus:outline-brand disabled:opacity-60",
    btn: "my-2.5 block w-full cursor-pointer rounded-xl px-4 py-3 text-center font-semibold disabled:cursor-not-allowed disabled:opacity-60",
    primary: "bg-brand text-white hover:bg-brand-dark",
    soft: "bg-soft text-brand",
    danger: "bg-danger text-white",
    link: "font-semibold text-brand hover:underline",
    linkBtn: "cursor-pointer rounded-xl px-3 py-2.5 text-left font-semibold text-muted",
    eyebrow: "text-[11px] font-bold tracking-wide text-brand",
    gridMain: "mb-4 grid items-start gap-4 lg:grid-cols-[1.7fr_1fr]",
    between: "flex flex-wrap items-center justify-between gap-3",
    table: "mt-2.5 w-full border-collapse",
    th: "border-b border-line px-2 py-2.5 text-left text-[11px] font-semibold text-muted",
    td: "border-b border-line px-2 py-3.5 align-middle",
    balance: "my-2.5 text-4xl font-bold",
    balanceSm: "my-2.5 text-3xl font-bold",
};

export const Card = ({ flush = false, className, ...props }) => (
    <section className={cx("rounded-2xl bg-white p-5", !flush && "mb-4", className)} {...props} />
);

export function Button({ variant = "primary", className, ...props }) {
    return <button className={cx(ui.btn, ui[variant], className)} {...props} />;
}

export const Input = ({ className, ...props }) => <input className={cx(ui.input, className)} {...props} />;

export function Field({ label, error, children }) {
    return (
        <label className="my-3 block text-xs font-semibold text-muted">
        {label}
        <div className="mt-1.5">{children}</div>
        {error && <small className="mt-1 block text-xs font-normal text-danger">{error}</small>}
        </label>
    );
}

export const Row = ({ label, total = false, children }) => (
    <div className={cx("flex justify-between gap-4 border-b border-line py-3", total && "mt-2 border-t text-base")}>
        <span className="text-muted">{label}</span>
        <b>{children}</b>
    </div>
);

const BADGES = {
    ACTIVE: ["Aktif", "bg-soft text-brand"],
    SUSPENDED: ["Ditangguhkan", "bg-danger-soft text-danger"],
    SUCCESS: ["Berhasil", "bg-soft text-brand"],
    PENDING: ["Menunggu", "bg-amber-100 text-amber-700"],
    FAILED: ["Gagal", "bg-danger-soft text-danger"],
};

export function Badge({ status }) {
    const [text, tone] = BADGES[status] || [status, "bg-amber-100 text-amber-700"];
    return <span className={cx("inline-block rounded-full px-3 py-0.5 text-xs font-bold", tone)}>{text}</span>;
}

const ALERTS = {
    error: "bg-danger-soft text-danger",
    success: "bg-soft text-brand",
    info: "bg-blue-50 text-blue-800",
};

export const Alert = ({ type = "error", children }) =>
    children ? <div className={cx("my-2.5 rounded-xl px-3 py-2.5 text-[13px]", ALERTS[type])}>{children}</div> : null;

export const Spinner = ({ text = "Memuat..." }) => <p className="py-4 text-center text-muted">{text}</p>;

export function useAsync(fn, deps) {
    const [state, setState] = useState({ data: null, error: "", loading: true });
    useEffect(() => {
        let alive = true;
        setState((s) => ({ ...s, loading: true, error: "" }));
        fn()
        .then((data) => alive && setState({ data, error: "", loading: false }))
        .catch((err) => alive && setState({ data: null, error: err.message, loading: false }));
        return () => {
        alive = false;
        };
        // eslint-disable-next-line react-hooks/exhaustive-deps
}, deps);
return state;
}

export function Pagination({ page, totalPages, onChange }) {
    if (!totalPages || totalPages <= 1) return null;
        const start = Math.max(0, page - 3);
        const pages = Array.from({ length: totalPages }, (_, i) => i + 1).slice(start, start + 5);
        const btn = "cursor-pointer rounded-lg px-3 py-1.5 font-semibold disabled:opacity-40";
    return (
        <div className="flex gap-1">
            <button className={cx(btn, ui.soft)} disabled={page <= 1} onClick={() => onChange(page - 1)}>‹</button>
            {pages.map((p) => (
                <button key={p} className={cx(btn, p === page ? "bg-brand text-white" : ui.soft)} onClick={() => onChange(p)}>{p}</button>
            ))}
            <button className={cx(btn, ui.soft)} disabled={page >= totalPages} onClick={() => onChange(page + 1)}>›</button>
        </div>
    );
}

// fake qr pola dibuat dari teks referensi.
export function FakeQr({ seed }) {
    const size = 25;
    let h = 0;
    for (const c of seed) h = (h * 31 + c.charCodeAt(0)) >>> 0;
        const cells = [];
        const finder = (x, y) => (x < 7 && y < 7) || (x >= size - 7 && y < 7) || (x < 7 && y >= size - 7);
    for (let y = 0; y < size; y++) {
        for (let x = 0; x < size; x++) {
            let on;
            if (finder(x, y)) {
                const lx = x >= size - 7 ? x - (size - 7) : x;
                const ly = y >= size - 7 ? y - (size - 7) : y;
                on = lx === 0 || ly === 0 || lx === 6 || ly === 6 || (lx >= 2 && lx <= 4 && ly >= 2 && ly <= 4);
            } else {
                h = (h * 1103515245 + 12345) >>> 0;
                on = (h >> 16) % 2 === 0;
            }
        if (on) cells.push(<rect key={`${x}-${y}`} x={x} y={y} width="1" height="1" />);
        }
    }
    return (
        <svg className="block w-full" viewBox={`0 0 ${size} ${size}`} shapeRendering="crispEdges" role="img" aria-label="Kode QR demo">
        {cells}
        </svg>
    );
}
