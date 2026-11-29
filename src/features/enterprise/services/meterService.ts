import { ENDPOINTS } from "../types/enterprise.constants";
import type { ListParams, Meter, PagedResult } from "../types/enterprise.types";
import { fetchCount, fetchPaged } from "./query";

export const getMeters = (
    params: ListParams,
): Promise<PagedResult<Meter>> => fetchPaged<Meter>(ENDPOINTS.meters, params);

export const getMeterCount = (): Promise<number> => fetchCount(ENDPOINTS.meters);
