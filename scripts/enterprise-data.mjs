import fs from "node:fs";

const DB_PATH = new URL("../db.json", import.meta.url);
const db = JSON.parse(fs.readFileSync(DB_PATH, "utf8"));

function createRandom(seed) {
    let value = seed;
    return () => {
        value = (value + 0x6d2b79f5) | 0;
        let next = Math.imul(value ^ (value >>> 15), 1 | value);
        next = (next + Math.imul(next ^ (next >>> 7), 61 | next)) ^ next;
        return ((next ^ (next >>> 14)) >>> 0) / 4294967296;
    };
}

const random = createRandom(20261127);
const derivedRandom = createRandom(20261128);
const int = (rnd, min, max) => min + Math.floor(rnd() * (max - min + 1));
const pick = (rnd, values) => values[int(rnd, 0, values.length - 1)];
const pad = (value, width = 3) => String(value).padStart(width, "0");
const NOW = Date.UTC(2026, 10, 27, 9, 0, 0);
const ago = (days, hours = 0) =>
    new Date(NOW - days * 864e5 - hours * 36e5).toISOString();
const slug = (value) =>
    value.toLowerCase().replace(/[^a-z]+/g, ".").replace(/^\.|\.$/g, "");
const sameId = (left, right) => String(left) === String(right);

const DEFAULT_ZONES = [
    ["Mangalore", "Mangalore, Karnataka", "575001"],
    ["Udupi", "Udupi, Karnataka", "576101"],
    ["Surathkal", "Surathkal, Karnataka", "575014"],
    ["Mulki", "Mulki, Karnataka", "574154"],
    ["Kotekar", "Kotekar, Karnataka", "575022"],
    ["Bajpe", "Bajpe, Karnataka", "574142"],
];
const FIRST_NAMES = [
    "Aarav", "Priya", "Imran", "Anita", "Raj", "Sneha", "Rohan", "Divya",
    "Karthik", "Meera", "Arjun", "Fatima", "Vikram", "Lakshmi", "Suresh",
    "Nisha", "Harish", "Pooja", "Naveen", "Kavya",
];
const LAST_NAMES = [
    "Kumar", "Rao", "Khan", "Shetty", "Bhat", "Nayak", "Pai", "Hegde",
    "Kamath", "Poojary", "Naik", "Acharya",
];
const created = [];

function requireArray(name) {
    if (!Array.isArray(db[name])) {
        throw new Error(`Expected db.${name} to be an array.`);
    }
    return db[name];
}

if (db.enterpriseZones === undefined) {
    db.enterpriseZones = DEFAULT_ZONES.map(([name, location, pincode], index) => ({
        id: index + 1,
        zoneCode: `ZN-${pad(index + 1)}`,
        name,
        location,
        pincode,
        description: `${name} distribution zone`,
        adminId: null,
        adminName: "",
        status: index === 5 ? "Deactivated" : "Active",
        totalMeters: 0,
    }));
    created.push("enterpriseZones");
}

const zones = requireArray("enterpriseZones");
const users = requireArray("users");
if (zones.length === 0) {
    throw new Error("Cannot seed Enterprise users without at least one zone.");
}
const initialUserCount = users.length;

let nextUserId = 1;
const usedUserIds = new Set(users.map((user) => String(user.id)));
function allocateUserId() {
    let id;
    do {
        id = `enterprise-user-${pad(nextUserId++, 4)}`;
    } while (usedUserIds.has(id));
    usedUserIds.add(id);
    return id;
}

const enterpriseRoles = new Set(["Enterprise Admin", "Zone Admin", "Consumer"]);
const enterpriseUsers = () =>
    users.filter((user) => enterpriseRoles.has(user.role));
function addUser(name, role, zone, status) {
    const id = allocateUserId();
    const user = {
        id,
        userCode: `USR-E-${pad(nextUserId - 1, 4)}`,
        name,
        email: `${slug(name)}.${id}@mdms.in`,
        phone: `+91 9${int(random, 100000000, 999999999)}`,
        role,
        zoneId: zone?.id ?? null,
        zoneName: zone?.name ?? null,
        status,
        createdOn: ago(int(random, 30, 800)).slice(0, 10),
    };
    users.push(user);
    return user;
}

if (!enterpriseUsers().some((user) => user.role === "Enterprise Admin")) {
    addUser("Meera Shenoy", "Enterprise Admin", null, "Active");
}

for (const zone of zones) {
    let zoneAdmin = enterpriseUsers().find(
        (user) => user.role === "Zone Admin" && sameId(user.zoneId, zone.id),
    );
    if (!zoneAdmin) {
        const name = `${pick(random, FIRST_NAMES)} ${pick(random, LAST_NAMES)}`;
        zoneAdmin = addUser(name, "Zone Admin", zone, "Active");
    }
    if (zone.adminId === null || zone.adminId === undefined || zone.adminId === "") {
        zone.adminId = zoneAdmin.id;
    }
    if (!zone.adminName) {
        zone.adminName = zoneAdmin.name;
    }

    let consumers = enterpriseUsers().filter(
        (user) => user.role === "Consumer" && sameId(user.zoneId, zone.id),
    );
    while (consumers.length < 12) {
        const name = `${pick(random, FIRST_NAMES)} ${pick(random, LAST_NAMES)}`;
        addUser(name, "Consumer", zone, random() < 0.88 ? "Active" : "Deactivated");
        consumers = enterpriseUsers().filter(
            (user) => user.role === "Consumer" && sameId(user.zoneId, zone.id),
        );
    }
}

if (users.length > initialUserCount) {
    created.push(`Enterprise users (${users.length - initialUserCount} records)`);
}

if (db.meters === undefined) {
    let id = 1;
    db.meters = [];
    for (const owner of enterpriseUsers().filter((user) => user.role === "Consumer")) {
        const zone = zones.find((item) => sameId(item.id, owner.zoneId));
        if (!zone) continue;
        const meterCount = random() < 0.25 ? 2 : 1;
        for (let index = 0; index < meterCount; index += 1) {
            const status =
                owner.status === "Active"
                    ? random() < 0.9 ? "Active" : "Pending"
                    : "Deactivated";
            db.meters.push({
                id,
                meterNo: `M-${1000 + id}`,
                ownerId: owner.id,
                ownerName: owner.name,
                zoneId: zone.id,
                zoneName: zone.name,
                status,
                address: `${int(random, 1, 99)}, ${pick(random, [
                    "MG Road",
                    "Car Street",
                    "Hampankatta",
                    "Kadri Road",
                    "Bunts Hostel Road",
                ])}, ${zone.name}`,
                installedOn: ago(int(random, 60, 1500)).slice(0, 10),
                tariff: pick(random, ["Domestic", "Commercial", "Industrial"]),
                lastReading: status === "Active" ? ago(0, int(random, 0, 30)) : null,
                lastReadingKwh: status === "Active" ? int(random, 2000, 9000) : null,
            });
            id += 1;
        }
    }
    created.push("meters");
}

const meters = requireArray("meters");
if (meters.length === 0) {
    throw new Error("Cannot seed alerts without at least one meter.");
}

function nextNumericId(rows) {
    const usedIds = new Set(rows.map((item) => String(item.id)));
    let id = rows.reduce((max, item) => {
        const numericId = Number(item.id);
        return Number.isFinite(numericId) ? Math.max(max, numericId) : max;
    }, 0) + 1;
    while (usedIds.has(String(id))) id += 1;
    return id;
}

const alertTypes = [
    ["High consumption", "Warning"],
    ["High consumption", "Critical"],
    ["Abnormal reading frequency", "Warning"],
    ["Meter inactive", "Critical"],
    ["Low consumption", "Info"],
    ["Tamper detected", "Critical"],
    ["Voltage fluctuation", "Warning"],
];
if (db.alerts === undefined) db.alerts = [];
const alerts = requireArray("alerts");
const initialAlertCount = alerts.length;
let nextAlertId = nextNumericId(alerts);
while (alerts.length < 36) {
    const meter = pick(random, meters);
    const [type, severity] = pick(random, alertTypes);
    alerts.push({
        id: nextAlertId,
        alertCode: `AL-${pad(nextAlertId, 4)}`,
        zoneId: meter.zoneId,
        zoneName: meter.zoneName,
        meterNo: meter.meterNo,
        type,
        message: `${type} detected on ${meter.meterNo}`,
        severity,
        status: pick(random, ["Open", "Open", "Acknowledged", "Resolved"]),
        createdAt: ago(int(random, 0, 40), int(random, 0, 23)),
    });
    nextAlertId += 1;
}
if (alerts.length > initialAlertCount) {
    created.push(`alerts (${alerts.length - initialAlertCount} records)`);
}

const actions = [
    ["Login", "Session"],
    ["Logout", "Session"],
    ["Create zone", "Zone"],
    ["Update zone", "Zone"],
    ["Deactivate meter", "Meter"],
    ["Activate meter", "Meter"],
    ["Update settings", "Settings"],
    ["View report", "Report"],
    ["Add customer", "User"],
];
if (db.auditLogs === undefined) db.auditLogs = [];
const auditLogs = requireArray("auditLogs");
const initialAuditLogCount = auditLogs.length;
let nextLogId = nextNumericId(auditLogs);
while (auditLogs.length < 45) {
    const [action, resourceType] = pick(random, actions);
    const resource =
        resourceType === "Meter"
            ? pick(random, meters).meterNo
            : resourceType === "Zone"
              ? pick(random, zones).name
              : resourceType;
    const actors = enterpriseUsers().filter((user) => user.role !== "Consumer");
    auditLogs.push({
        id: nextLogId,
        logCode: `LOG-${pad(nextLogId, 4)}`,
        timestamp: ago(int(random, 0, 30), int(random, 0, 23)),
        user: actors.length ? pick(random, actors).name : "System",
        action,
        resource,
        status: random() < 0.9 ? "Success" : "Failed",
    });
    nextLogId += 1;
}
if (auditLogs.length > initialAuditLogCount) {
    created.push(`audit logs (${auditLogs.length - initialAuditLogCount} records)`);
}

if (db.enterpriseSettings === undefined) {
    db.enterpriseSettings = {
        dataRetention: { meterReadingsMonths: 36, billsYears: 7 },
        policies: { autoLogoutMinutes: 30, auditLogRetentionDays: 365 },
        localisation: {
            timeZone: "Asia/Kolkata",
            defaultLanguage: "en",
            currency: "INR",
        },
        notifications: {
            emailEnabled: true,
            smsEnabled: false,
            pushEnabled: true,
            criticalAlertsOnly: false,
        },
    };
    created.push("enterpriseSettings");
}

for (const zone of zones) {
    zone.totalMeters = meters.filter((meter) => sameId(meter.zoneId, zone.id)).length;
}

const zoneTotals = zones.map((zone) => {
    const avgKwh = int(derivedRandom, 160, 420);
    return {
        id: zone.id,
        zoneId: zone.id,
        zone: zone.name,
        avgKwh,
        totalKwh: avgKwh * zone.totalMeters,
    };
});
db.zoneAverages = zoneTotals;

const months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
const periods = {
    Week: {
        labels: ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"],
        share: 1 / 30,
    },
    Month: {
        labels: ["Week 1", "Week 2", "Week 3", "Week 4", "Week 5"],
        share: 1 / 4.3,
    },
    Year: { labels: months, share: 1 },
};
db.zoneComparison = [];
let comparisonId = 1;
for (const [period, config] of Object.entries(periods)) {
    for (const label of config.labels) {
        const row = { id: comparisonId, period, label };
        for (const total of zoneTotals) {
            row[total.zone] = Math.round(
                total.totalKwh * config.share * (0.85 + derivedRandom() * 0.3),
            );
        }
        db.zoneComparison.push(row);
        comparisonId += 1;
    }
}

const trackedUsers = enterpriseUsers();
const activeUsers = trackedUsers.filter((user) => user.status === "Active").length;
const deactivatedUsers = trackedUsers.length - activeUsers;
db.userStatusByYear = [
    [2023, 0.55],
    [2024, 0.7],
    [2025, 0.85],
    [2026, 1],
].map(([year, factor], index) => ({
    id: index + 1,
    year,
    active: Math.round(activeUsers * factor),
    deactivated:
        year === 2026
            ? deactivatedUsers
            : Math.round(deactivatedUsers * factor) + int(derivedRandom, 0, 3),
}));

fs.writeFileSync(DB_PATH, `${JSON.stringify(db, null, 2)}\n`);
console.log(`Added: ${created.join(", ") || "no base collections"}`);
console.log("Rebuilt: zoneAverages, zoneComparison, userStatusByYear, enterpriseZones[].totalMeters");
