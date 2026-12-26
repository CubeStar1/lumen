class FloorPlanError(Exception):
    """Base for errors that are reported to the client."""


class InvalidImageError(FloorPlanError):
    pass


class ModelError(FloorPlanError):
    pass


class PlanNotFoundError(FloorPlanError):
    def __init__(self, plan_id: str):
        super().__init__(f"No saved plan with id '{plan_id}'.")


class PlanRejectedError(FloorPlanError):
    def __init__(self, problems: list[str]):
        super().__init__("The plan could not be interpreted: " + "; ".join(problems))
        self.problems = problems


class FurnishingError(FloorPlanError):
    def __init__(self):
        super().__init__("No furniture could be placed this time. Your plan is unchanged.")


class NothingToUndoError(FloorPlanError):
    def __init__(self):
        super().__init__("There is no change to undo.")


class VersionNotFoundError(FloorPlanError):
    def __init__(self, version: int):
        super().__init__(f"The plan has no version {version}.")


class PlanChangedError(FloorPlanError):
    def __init__(self):
        super().__init__("The plan was changed in the meantime, so this was not saved.")


class AssistantBusyError(FloorPlanError):
    def __init__(self):
        super().__init__("The assistant is still working on this plan.")


class ChatNotFoundError(FloorPlanError):
    def __init__(self, chat_id: str):
        super().__init__(f"The plan has no conversation with id '{chat_id}'.")


class MessageNotFoundError(FloorPlanError):
    def __init__(self, message_id: str):
        super().__init__(f"No message with id '{message_id}'.")


class PhotoBusyError(FloorPlanError):
    def __init__(self):
        super().__init__("A photo of this plan is already being made.")


class PhotoNotFoundError(FloorPlanError):
    def __init__(self, photo_id: str):
        super().__init__(f"The plan has no photo with id '{photo_id}'.")


class LevelNotFoundError(FloorPlanError):
    def __init__(self, level: int):
        super().__init__(f"The plan has no level {level}.")


class JobNotFoundError(FloorPlanError):
    def __init__(self, job_id: str):
        super().__init__(f"No job with id '{job_id}'.")
