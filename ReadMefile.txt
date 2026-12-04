API Testing 

=== API testing flow and payloads====

1. Admin user. 

PostMethod

https://localhost:7113/auth/login

{
  "email": "admin@car.local",
  "password": "Pass@word1"
}

response: 

{
    "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJodHRwOi8vc2NoZW1hcy54bWxzb2FwLm9yZy93cy8yMDA1LzA1L2lkZW50aXR5L2NsYWltcy9uYW1laWRlbnRpZmllciI6IjFkZWI0MDNkLTY5ZTItNDg4Zi1hMjVlLTU5YWExZTNhZjhiZCIsImh0dHA6Ly9zY2hlbWFzLnhtbHNvYXAub3JnL3dzLzIwMDUvMDUvaWRlbnRpdHkvY2xhaW1zL2VtYWlsYWRkcmVzcyI6ImFkbWluQGNhci5sb2NhbCIsImh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd3MvMjAwOC8wNi9pZGVudGl0eS9jbGFpbXMvcm9sZSI6IkNhci5BZG1pbiIsImV4cCI6MTc5NjQwODQ4NiwiaXNzIjoiQ0FSLkxvY2FsIiwiYXVkIjoiQ0FSLldlYiJ9.TgsYyUWLeRa1LcJrmaOo0eXOshbROYFIs6OtSGFEsJM",
    "user": {
        "id": "1deb403d-69e2-488f-a25e-59aa1e3af8bd",
        "email": "admin@car.local",
        "displayName": "Ada Admin",
        "roles": [
            "Car.Admin"
        ]
    }
}


================================================================================

2. creating users with roles
Post Method

Authentication :
Barrear -: eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJodHRwOi8vc2NoZW1hcy54bWxzb2FwLm9yZy93cy8yMDA1LzA1L2lkZW50aXR5L2NsYWltcy9uYW1laWRlbnRpZmllciI6IjFkZWI0MDNkLTY5ZTItNDg4Zi1hMjVlLTU5YWExZTNhZjhiZCIsImh0dHA6Ly9zY2hlbWFzLnhtbHNvYXAub3JnL3dzLzIwMDUvMDUvaWRlbnRpdHkvY2xhaW1zL2VtYWlsYWRkcmVzcyI6ImFkbWluQGNhci5sb2NhbCIsImh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd3MvMjAwOC8wNi9pZGVudGl0eS9jbGFpbXMvcm9sZSI6IkNhci5BZG1pbiIsImV4cCI6MTc5NjQwODQ4NiwiaXNzIjoiQ0FSLkxvY2FsIiwiYXVkIjoiQ0FSLldlYiJ9.TgsYyUWLeRa1LcJrmaOo0eXOshbROYFIs6OtSGFEsJM

https://localhost:7113/api/admin/users

{
  "email": "qa3@car.local",
  "displayName": "QA Engineer3",
  "password": "Pass@word1",
  "roles": ["Car.Initiator"]
}
response:

{
    "id": "834fd3bd-c747-44c5-a1b5-c7f47c49415b",
    "email": "qa2@car.local",
    "displayName": "QA Engineer2",
    "isActive": true,
    "roles": [
        "Car.Initiator"
    ]
}

=========================================================================

3. adding the roles

PUt method

https://localhost:7113/api/admin/users/834fd3bd-c747-44c5-a1b5-c7f47c49415b/roles

{
  "roles": ["Car.Initiator", "Car.Owner","Car.Approver"]
}
response:

{
    "id": "834fd3bd-c747-44c5-a1b5-c7f47c49415b",
    "email": "qa2@car.local",
    "displayName": "QA Engineer2",
    "isActive": true,
    "roles": [
        "Car.Approver",
        "Car.Initiator",
        "Car.Owner"
    ]
}

=================================================================================

4. Users login

https://localhost:7113/api/login

{
  "email": "initiator@car.local",
  "password": "Pass@word1"
}

{
    "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJodHRwOi8vc2NoZW1hcy54bWxzb2FwLm9yZy93cy8yMDA1LzA1L2lkZW50aXR5L2NsYWltcy9uYW1laWRlbnRpZmllciI6ImViYjg5Nzg5LTllZjctNDQ0YS04OWEyLTIwYWY2NzMwMDU5MiIsImh0dHA6Ly9zY2hlbWFzLnhtbHNvYXAub3JnL3dzLzIwMDUvMDUvaWRlbnRpdHkvY2xhaW1zL2VtYWlsYWRkcmVzcyI6ImluaXRpYXRvckBjYXIubG9jYWwiLCJodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dzLzIwMDgvMDYvaWRlbnRpdHkvY2xhaW1zL3JvbGUiOiJDYXIuSW5pdGlhdG9yIiwiZXhwIjoxNzk2NDA4NzY1LCJpc3MiOiJDQVIuTG9jYWwiLCJhdWQiOiJDQVIuV2ViIn0.oSL72Tv5oHgNqXsuXShVZIfsuG2jbJFv9maW9k-qfQw",
    "user": {
        "id": "ebb89789-9ef7-444a-89a2-20af67300592",
        "email": "initiator@car.local",
        "displayName": "Ivy Initiator",
        "roles": [
            "Car.Initiator"
        ]
    }
}

=======================================================================================

5. creating car

post:

https://localhost:7113/api/cars

{
  "title": "Brake torque drift",
  "description": "Torque drift detected during line validation.",
  "source": "ProductionIssue",
  "severity": "High",
  "plant": "Plant-A",
  "line": "Line-1",
  "partNumber": "PN-1001",
  "dueDate": "2026-12-10",
  "ownerId": "ebb89789-9ef7-444a-89a2-20af67300592",
  "approverId": "834fd3bd-c747-44c5-a1b5-c7f47c49415b"
}

response

{
    "description": "Torque drift detected during line validation.",
    "source": "ProductionIssue",
    "initiatorId": "ebb89789-9ef7-444a-89a2-20af67300592",
    "initiatorName": "Ivy Initiator",
    "ownerId": "ebb89789-9ef7-444a-89a2-20af67300592",
    "approverId": "834fd3bd-c747-44c5-a1b5-c7f47c49415b",
    "history": [
        {
            "id": "fd22b963-03bb-4536-bd2a-27934b5a032c",
            "actionType": "CarCreated",
            "description": "CAR draft created.",
            "changedBy": "ebb89789-9ef7-444a-89a2-20af67300592",
            "changedUtc": "2026-12-04T10:31:37.2735338",
            "fromStatus": null,
            "toStatus": "Draft"
        }
    ],
    "canEditDraft": true,
    "canOpen": true,
    "id": "a2e5fbf2-c179-4ef5-b0ed-7a35a5cc9613",
    "number": "CAR-2026-0001",
    "title": "Brake torque drift",
    "status": "Draft",
    "severity": "High",
    "plant": "Plant-A",
    "line": "Line-1",
    "dueDate": "2026-12-10",
    "ownerName": "Ivy Initiator",
    "approverName": "QA Engineer2",
    "isOverdue": false,
    "rowVersion": "sawHilgef0eO4/OpHQU/oQ=="
}


===============================================================================

6. getting draft cars

Get Method

https://localhost:7113/api/cars?status=Draft

{
    "items": [
        {
            "id": "a2e5fbf2-c179-4ef5-b0ed-7a35a5cc9613",
            "number": "CAR-2026-0001",
            "title": "Brake torque drift",
            "status": "Draft",
            "severity": "High",
            "plant": "Plant-A",
            "line": "Line-1",
            "dueDate": "2026-12-10",
            "ownerName": "Ivy Initiator",
            "approverName": "QA Engineer2",
            "isOverdue": false,
            "rowVersion": "sawHilgef0eO4/OpHQU/oQ=="
        }
    ],
    "totalCount": 1
}


===================================================================================

7. get crs id details

Get 

https://localhost:7113/api/cars/a2e5fbf2-c179-4ef5-b0ed-7a35a5cc9613

{
    "description": "Torque drift detected during line validation.",
    "source": "ProductionIssue",
    "initiatorId": "ebb89789-9ef7-444a-89a2-20af67300592",
    "initiatorName": "Ivy Initiator",
    "ownerId": "ebb89789-9ef7-444a-89a2-20af67300592",
    "approverId": "834fd3bd-c747-44c5-a1b5-c7f47c49415b",
    "history": [
        {
            "id": "fd22b963-03bb-4536-bd2a-27934b5a032c",
            "actionType": "CarCreated",
            "description": "CAR draft created.",
            "changedBy": "ebb89789-9ef7-444a-89a2-20af67300592",
            "changedUtc": "2026-12-04T10:31:37.2735338",
            "fromStatus": null,
            "toStatus": "Draft"
        }
    ],
    "canEditDraft": true,
    "canOpen": true,
    "id": "a2e5fbf2-c179-4ef5-b0ed-7a35a5cc9613",
    "number": "CAR-2026-0001",
    "title": "Brake torque drift",
    "status": "Draft",
    "severity": "High",
    "plant": "Plant-A",
    "line": "Line-1",
    "dueDate": "2026-12-10",
    "ownerName": "Ivy Initiator",
    "approverName": "QA Engineer2",
    "isOverdue": false,
    "rowVersion": "sawHilgef0eO4/OpHQU/oQ=="
}


==============================================================================================

8. 