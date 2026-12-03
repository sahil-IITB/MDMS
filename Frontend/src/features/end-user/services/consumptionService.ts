
import backendApi from "../../../services/backendApi";
import type { TimeRange } from "../../../shared/components/ChartCard/TimeRangeToggle";
import type { ConsumptionPoint, DashboardSummary } from "../types/consumption";

export const getDashboardSummary = () =>
    backendApi.get<DashboardSummary>("/end-user/dashboard");

export const getConsumption = (range: TimeRange) =>
    backendApi.get<ConsumptionPoint[]>("/end-user/consumption", { params: { range } });
