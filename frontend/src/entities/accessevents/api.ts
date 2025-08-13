import { http, toApiError } from "../../shared/api/http";
import type { AccessEventCreateDTO, AccessEventReadDTO } from "./types";

export const AccessEventsApi = {
  async list(params: {
    employeeId?: number;
    roomId?: number;
    status?: "Allowed" | "Denied";
    direction?: "In" | "Out";
    dateFrom?: string;
    dateTo?: string;
    page?: number;
    pageSize?: number;
  } = {}): Promise<AccessEventReadDTO[]> {
    try { const r = await http.get<AccessEventReadDTO[]>("/accessevents", { params }); return r.data; }
    catch (e) { throw toApiError(e); }
  },

  async create(payload: AccessEventCreateDTO): Promise<AccessEventReadDTO> {
    try { const r = await http.post<AccessEventReadDTO>("/accessevents", payload); return r.data; }
    catch (e) { throw toApiError(e); }
  },

  async remove(id: number): Promise<void> {
    try { await http.delete<void>(`/accessevents/${id}`); }
    catch (e) { throw toApiError(e); }
  },
};
