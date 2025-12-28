# Master Refactoring Plan

This file tracks the architectural refactoring of the project to improve stability, maintainability, and user experience.

- [ ] **Phase 1: Service-Oriented Architecture Refactoring**
  - [ ] Create `IDataProvider` interface.
  - [ ] Create `CsvDataProvider` and move existing CSV loading logic into it.
  - [ ] Create `IAlignmentService` and move the SVD calculation into a new `SvdAlignmentService`.
  - [ ] Refactor `AlignController` to be a simple orchestrator that uses the new services.
  - [ ] Refactor all manager scripts to register themselves with the `ServiceLocator` in `Awake` and resolve dependencies in `Start`.
  - [ ] Remove the `SceneContext` script, as its functionality will be absorbed by the new self-registering system.

- [ ] **Phase 2: Global State and UI/UX Refactoring**
  - [ ] Create `AppStateManager` to manage global application state (`EAppState`).
  - [ ] Refactor `GeospatialUIManager` to be fully state-driven.
  - [ ] Replace all user-facing `Debug.Log` and `Debug.LogError` calls with calls to the `GeospatialUIManager` to display messages on screen.
  - [ ] Implement a centralized `try-catch` error handling mechanism that shows errors to the user.

- [ ] **Phase 3: New Feature - Coordinate Persistence**
  - [ ] Create `CoordinateCaptureService` to manage capturing and storing alignment point sets.
  - [ ] Implement `SaveSetToFile()` and `LoadSetFromFile()` using JSON and the application's persistent data path.
  - [ ] Integrate this service into the `InteractiveAlignmentManager`.
  - [ ] (Future) Add UI buttons for saving and loading these alignment sets.
