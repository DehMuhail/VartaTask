export type AccessDirection = "In" | "Out";
export type AccessStatus = "Allowed" | "Denied";

export type AccessEventReadDTO = {
  id: number;
  employeeId: number;
  employeeName: string;
  roomId: number;
  roomName: string;
  direction: AccessDirection;
  status: AccessStatus;
  reason?: string | null;
  eventTime: string; 
};

export type AccessEventCreateDTO = {
  employeeId: number;
  roomId: number;
  direction: AccessDirection;
  eventTime?: string | null;
};
