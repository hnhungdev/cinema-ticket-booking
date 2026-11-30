export interface CinemaDto{
    id: string;
    name: string;
    imageUrl: string;
    address: string;
    isActive: boolean;
}

export interface CreateCinemaDto{
    name: string;
    imageUrl: string;
    address: string;
}

export interface UpdateCinemaDto{
    name: string;
    imageUrl: string;
    address: string;
}

export interface GetCinemaRequest{
    searchTerm?: string;
    pageNumber?: number;
    pageSize?: number;
}