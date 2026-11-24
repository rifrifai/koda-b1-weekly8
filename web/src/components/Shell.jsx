import { Link, NavLink, useNavigate } from "react-router-dom";
import { useAuth } from "../auth.jsx";
import { cx, initials, ui } from "../utils.jsx";

export function Logo({ light = false }) {
    return (
        <div className="flex items-center gap-2 text-xl font-semibold">
        <span className={cx("grid size-7.5 place-items-center rounded-lg font-bold", light ? "bg-white text-brand" : "bg-brand text-white")}>k</span>
        <span>koda <b className={cx("font-semibold", light ? "text-white" : "text-brand")}>wallet</b></span>
        </div>
    );
}

const customerMenu = [
    { to: "/beranda", label: "Beranda" },
    { to: "/isi-saldo", label: "Isi Saldo" },
    { to: "/transfer", label: "Transfer" },
    { to: "/aktivitas", label: "Aktivitas" },
    { to: "/pengaturan", label: "Pengaturan" },
];
const adminMenu = [
    { to: "/admin", label: "Ringkasan", end: true },
    { to: "/admin/pengguna", label: "Pengguna" },
    { to: "/admin/profil", label: "Profil" },
];

export function Shell({ eyebrow, title, subtitle, children }) {
    const { user, logout } = useAuth();
    const navigate = useNavigate();
    const isAdmin = user.role === "ADMIN";

    function keluar() {
        logout();
        navigate("/login");
    }

    return (
        <div className="grid min-h-screen md:grid-cols-[240px_1fr]">
            <aside className="flex flex-col gap-1.5 border-b border-line bg-white p-4 md:border-r md:border-b-0 md:py-5">
                <Logo />
                <p className="mx-2 mt-5 mb-2 hidden text-[11px] font-bold tracking-wide text-muted md:block">
                {isAdmin ? "PENGELOLAAN" : "MENU UTAMA"}
                </p>
                <nav className="mt-2 flex flex-row flex-wrap gap-1 md:flex-col">
                {(isAdmin ? adminMenu : customerMenu).map((m) => (
                    <NavLink
                    key={m.to}
                    to={m.to}
                    end={m.end}
                    className={({ isActive }) =>
                        cx("rounded-xl px-3 py-2.5 font-semibold", isActive ? "bg-soft text-brand" : "text-muted hover:bg-page")
                    }
                    >
                    {m.label}
                    </NavLink>
                ))}
                <button className={ui.linkBtn} onClick={keluar}>Keluar</button>
                </nav>
                <div className="mt-auto hidden flex-col gap-1 rounded-xl bg-soft p-3.5 md:flex">
                <small className="text-[11px] text-muted">BUTUH BANTUAN?</small>
                <b>Pusat Bantuan</b>
                <span className="text-[11px] text-muted">Panduan dan informasi akun</span>
                </div>
            </aside>

            <main className="min-w-0 p-4 md:px-9 md:py-7">
                <header className="mb-5 flex items-start justify-between gap-3">
                <div>
                    <p className={ui.eyebrow}>{eyebrow}</p>
                    <h1 className="my-1 text-2xl font-bold">{title}</h1>
                    {subtitle && <p className="text-muted">{subtitle}</p>}
                </div>
                <div className="flex items-center rounded-full bg-white py-1.5 pr-4 pl-1.5 font-semibold whitespace-nowrap">
                    <span className="mr-1.5 grid size-6.5 place-items-center rounded-full bg-brand text-[11px] font-bold text-white">
                    {initials(user.fullName)}
                    </span>
                    {user.fullName.split(" ")[0]}
                </div>
                </header>
                {children}
            </main>
        </div>
    );
}

export function Focus({ backTo, backLabel, onBack, children }) {
    const back = "mb-3.5 inline-block cursor-pointer font-semibold text-brand";
    return (
        <div className="min-h-screen p-4 md:px-9 md:py-7">
        <header><Logo /></header>
        <div className="mx-auto my-6 max-w-md">
            {backTo && <Link className={back} to={backTo}>← {backLabel}</Link>}
            {onBack && <button className={back} onClick={onBack}>← {backLabel}</button>}
            <div className="rounded-2xl bg-white p-8">{children}</div>
        </div>
        </div>
    );
}

export function AuthLayout({ headline, text, children }) {
    return (
        <div className="grid min-h-screen lg:grid-cols-[1fr_1.3fr]">
        <section className="flex flex-col justify-between gap-4 bg-brand p-6 text-white lg:px-11 lg:py-8">
            <Logo light />
            <div>
            <h2 className="text-3xl leading-tight font-bold lg:text-4xl">{headline}</h2>
            <p className="mt-2 max-w-xs opacity-85">{text}</p>
            </div>
            <span />
        </section>
        <section className="grid place-items-center bg-white p-7">
            <div className="w-full max-w-lg">{children}</div>
        </section>
        </div>
    );
}
